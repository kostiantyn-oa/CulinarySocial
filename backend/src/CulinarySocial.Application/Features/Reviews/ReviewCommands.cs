using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Security;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Reviews;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Reviews;

// ---------- Спільні перевірки ----------

internal static class ReviewRules
{
    public static void ValidRating<T>(this IRuleBuilder<T, int> rule)
        => rule.InclusiveBetween(ReviewConstraints.MinRating, ReviewConstraints.MaxRating).WithMessage("Оцініть рецепт від 1 до 5 зірок.");

    public static void ValidText<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Напишіть кілька слів про те, як вийшло.")
            .MaximumLength(ReviewConstraints.TextMaxLength).WithMessage($"Не більше {ReviewConstraints.TextMaxLength} символів.");

    public static void ValidPhotos<T>(this IRuleBuilder<T, IReadOnlyList<Guid>> rule)
        => rule.NotNull().Must(ids => ids.Distinct().Count() <= ReviewConstraints.MaxPhotos)
            .WithMessage($"Не більше {ReviewConstraints.MaxPhotos} фото.");

    public static Task EnsureCanWriteAsync(IApplicationDbContext db, Guid userId, CancellationToken cancellationToken)
        => EmailConfirmationGuard.EnsureConfirmedAsync(db, userId, "Підтвердьте email, щоб залишати відгуки.", cancellationToken);

    /// <summary>Фото відгуку — лише власні завантаження (чужий mediaId підставити не вийде).</summary>
    public static async Task EnsureOwnPhotosAsync(IApplicationDbContext db, Guid userId, IReadOnlyList<Guid> photoIds, CancellationToken cancellationToken)
    {
        var ids = photoIds.Distinct().ToList();
        if (ids.Count > 0 && await db.MediaFiles.CountAsync(m => ids.Contains(m.Id) && m.OwnerId == userId, cancellationToken) != ids.Count)
        {
            throw new ValidationException([new ValidationFailure("PhotoIds", "Деякі фото не знайдено. Завантажте їх ще раз.")]);
        }
    }

    /// <summary>До відгуку можна прикріпити лише власну версію цього самого рецепта.</summary>
    public static async Task EnsureOwnAdaptationAsync(
        IApplicationDbContext db, Guid userId, Guid recipeId, Guid? adaptationId, CancellationToken cancellationToken)
    {
        if (adaptationId is not null
            && !await db.RecipeAdaptations.AnyAsync(a => a.Id == adaptationId && a.UserId == userId && a.RecipeId == recipeId, cancellationToken))
        {
            throw new ValidationException([new ValidationFailure("AdaptationId", "Цієї версії рецепта вже немає. Оберіть іншу.")]);
        }
    }

    /// <summary>Відгук на видимий рецепт (опублікований, автор активний), інакше 404.</summary>
    public static async Task<(Review Review, Guid RecipeAuthorId)> LoadAsync(IApplicationDbContext db, Guid reviewId, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.Include(r => r.Photos).FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken)
            ?? throw new NotFoundException("Відгук не знайдено.");
        var (_, authorId) = await PublicRecipes.GetAsync(db, review.RecipeId, cancellationToken);
        return (review, authorId);
    }
}

// ---------- Створити ----------

/// <summary>POST /api/recipes/{id}/reviews</summary>
public sealed record CreateReviewCommand(Guid RecipeId, int Rating, string Text, IReadOnlyList<Guid> PhotoIds, Guid? AdaptationId = null) : IRequest<ReviewDto>;

public sealed class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator()
    {
        RuleFor(x => x.Rating).ValidRating();
        RuleFor(x => x.Text).ValidText();
        RuleFor(x => x.PhotoIds).ValidPhotos();
    }
}

internal sealed class CreateReviewCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCounters counters, ReviewReader reader, Notifier notifier)
    : IRequestHandler<CreateReviewCommand, ReviewDto>
{
    public async Task<ReviewDto> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (recipeId, authorId) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);

        if (authorId == me)
        {
            throw new ForbiddenAccessException("Оцінювати власний рецепт не можна.");
        }
        await ReviewRules.EnsureCanWriteAsync(db, me, cancellationToken);
        if (await db.Reviews.AnyAsync(r => r.RecipeId == recipeId && r.UserId == me, cancellationToken))
        {
            throw new ConflictException("Ви вже залишили відгук на цей рецепт — його можна відредагувати.");
        }
        // Прихований відгук глобальний фільтр не показує, але місце він займає (унікальний індекс)
        if (await db.Reviews.IgnoreQueryFilters().AnyAsync(r => r.RecipeId == recipeId && r.UserId == me && r.DeletedAt == null && r.IsHidden, cancellationToken))
        {
            throw new ConflictException("Ваш відгук на цей рецепт приховала модерація.");
        }
        await ReviewRules.EnsureOwnPhotosAsync(db, me, request.PhotoIds, cancellationToken);
        await ReviewRules.EnsureOwnAdaptationAsync(db, me, recipeId, request.AdaptationId, cancellationToken);

        var review = Review.Create(recipeId, me, request.Rating, request.Text, request.PhotoIds);
        review.AttachAdaptation(request.AdaptationId);
        db.Reviews.Add(review);
        await notifier.ReviewAddedAsync(review, authorId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(recipeId, cancellationToken);

        return await reader.BuildAsync(review.Id, cancellationToken);
    }
}

// ---------- Редагувати ----------

/// <summary>PUT /api/reviews/{id} — лише власник відгуку.</summary>
public sealed record UpdateReviewCommand(Guid ReviewId, int Rating, string Text, IReadOnlyList<Guid> PhotoIds, Guid? AdaptationId = null) : IRequest<ReviewDto>;

public sealed class UpdateReviewCommandValidator : AbstractValidator<UpdateReviewCommand>
{
    public UpdateReviewCommandValidator()
    {
        RuleFor(x => x.Rating).ValidRating();
        RuleFor(x => x.Text).ValidText();
        RuleFor(x => x.PhotoIds).ValidPhotos();
    }
}

internal sealed class UpdateReviewCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCounters counters, ReviewReader reader)
    : IRequestHandler<UpdateReviewCommand, ReviewDto>
{
    public async Task<ReviewDto> Handle(UpdateReviewCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (review, _) = await ReviewRules.LoadAsync(db, request.ReviewId, cancellationToken);
        if (review.UserId != me)
        {
            throw new ForbiddenAccessException("Редагувати відгук може лише його автор.");
        }
        await ReviewRules.EnsureCanWriteAsync(db, me, cancellationToken);
        await ReviewRules.EnsureOwnPhotosAsync(db, me, request.PhotoIds, cancellationToken);
        await ReviewRules.EnsureOwnAdaptationAsync(db, me, review.RecipeId, request.AdaptationId, cancellationToken);

        review.Edit(request.Rating, request.Text, request.PhotoIds);
        review.AttachAdaptation(request.AdaptationId);
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(review.RecipeId, cancellationToken);

        return await reader.BuildAsync(review.Id, cancellationToken);
    }
}

// ---------- Видалити ----------

/// <summary>DELETE /api/reviews/{id} — лише власник (модератор — через панель модерації); м'яко, рейтинг перераховується.</summary>
public sealed record DeleteReviewCommand(Guid ReviewId) : IRequest;

internal sealed class DeleteReviewCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCounters counters, Notifier notifier)
    : IRequestHandler<DeleteReviewCommand>
{
    public async Task Handle(DeleteReviewCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == request.ReviewId, cancellationToken)
            ?? throw new NotFoundException("Відгук не знайдено.");
        if (review.UserId != me)
        {
            throw new ForbiddenAccessException("Видалити відгук може лише його автор.");
        }

        review.SetAuthorsChoice(false);
        db.Reviews.Remove(review); // м'яко — інтерцептор заповнить DeletedAt
        await notifier.ReviewDeletedAsync(review.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(review.RecipeId, cancellationToken);
    }
}

// ---------- Відповідь автора ----------

/// <summary>PUT /api/reviews/{id}/reply — автор рецепта; одна відповідь на відгук (її можна виправити).</summary>
public sealed record ReplyToReviewCommand(Guid ReviewId, string Text) : IRequest<ReviewDto>;

public sealed class ReplyToReviewCommandValidator : AbstractValidator<ReplyToReviewCommand>
{
    public ReplyToReviewCommandValidator()
    {
        RuleFor(x => x.Text).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Напишіть відповідь.")
            .MaximumLength(ReviewConstraints.ReplyMaxLength).WithMessage($"Не більше {ReviewConstraints.ReplyMaxLength} символів.");
    }
}

internal sealed class ReplyToReviewCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, ReviewReader reader, TimeProvider timeProvider, Notifier notifier)
    : IRequestHandler<ReplyToReviewCommand, ReviewDto>
{
    public async Task<ReviewDto> Handle(ReplyToReviewCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (review, recipeAuthorId) = await ReviewRules.LoadAsync(db, request.ReviewId, cancellationToken);
        if (recipeAuthorId != me)
        {
            throw new ForbiddenAccessException("Відповідати на відгуки може лише автор рецепта.");
        }

        var isFirstReply = review.AuthorReply is null;
        review.SetAuthorReply(request.Text, timeProvider.GetUtcNow());
        if (isFirstReply)
        {
            await notifier.ReviewRepliedAsync(review, me, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(review.Id, cancellationToken);
    }
}

// ---------- «Вибір автора» ----------

/// <summary>
/// PUT /api/reviews/{id}/authors-choice — автор рецепта позначає найкращий відгук.
/// Бейдж один на рецепт: нова позначка знімає попередню.
/// </summary>
public sealed record SetAuthorsChoiceCommand(Guid ReviewId, bool IsAuthorsChoice) : IRequest<ReviewDto>;

internal sealed class SetAuthorsChoiceCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, ReviewReader reader, Notifier notifier)
    : IRequestHandler<SetAuthorsChoiceCommand, ReviewDto>
{
    public async Task<ReviewDto> Handle(SetAuthorsChoiceCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (review, recipeAuthorId) = await ReviewRules.LoadAsync(db, request.ReviewId, cancellationToken);
        if (recipeAuthorId != me)
        {
            throw new ForbiddenAccessException("Позначати «Вибір автора» може лише автор рецепта.");
        }

        if (request.IsAuthorsChoice)
        {
            var previous = await db.Reviews
                .Where(r => r.RecipeId == review.RecipeId && r.IsAuthorsChoice && r.Id != review.Id)
                .ToListAsync(cancellationToken);
            previous.ForEach(r => r.SetAuthorsChoice(false));
        }

        if (request.IsAuthorsChoice && !review.IsAuthorsChoice)
        {
            await notifier.AuthorsChoiceAsync(review, me, cancellationToken);
        }
        review.SetAuthorsChoice(request.IsAuthorsChoice);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(review.Id, cancellationToken);
    }
}
