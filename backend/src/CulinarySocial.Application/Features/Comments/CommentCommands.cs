using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Security;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Comments;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Comments;

internal static class CommentRules
{
    public const string TargetMessage = "Вкажіть рівно один об'єкт обговорення: рецепт, пост або сет меню.";

    public static bool HasSingleTarget(Guid? recipeId, Guid? postId, Guid? menuSetId)
        => new[] { recipeId, postId, menuSetId }.Count(id => id.HasValue) == 1;

    public static void ValidText<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Напишіть коментар.")
            .MaximumLength(CommentConstraints.TextMaxLength).WithMessage($"Не більше {CommentConstraints.TextMaxLength} символів.");

    public static Task EnsureCanWriteAsync(IApplicationDbContext db, Guid userId, CancellationToken cancellationToken)
        => EmailConfirmationGuard.EnsureConfirmedAsync(db, userId, "Підтвердьте email, щоб коментувати.", cancellationToken);

    /// <summary>Видимий (не видалений і не прихований) коментар на видимому об'єкті, інакше 404.</summary>
    public static async Task<(Comment Comment, CommentTarget Target)> LoadAsync(
        IApplicationDbContext db, Guid commentId, CancellationToken cancellationToken)
    {
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted && !c.IsHidden, cancellationToken)
            ?? throw new NotFoundException("Коментар не знайдено.");
        return (comment, await CommentTargets.ResolveAsync(db, comment, cancellationToken));
    }
}

// ---------- Написати (коментар або відповідь) ----------

/// <summary>
/// POST /api/comments. ParentId — відповідь. Відповідь на відповідь чіпляється до кореня гілки
/// (вкладеність в один рівень), фронтенд додає «@ім'я» на початок тексту.
/// </summary>
public sealed record CreateCommentCommand(Guid? RecipeId, Guid? PostId, Guid? MenuSetId, Guid? ParentId, string Text) : IRequest<CommentDto>;

public sealed class CreateCommentCommandValidator : AbstractValidator<CreateCommentCommand>
{
    public CreateCommentCommandValidator()
    {
        RuleFor(x => x.RecipeId)
            .Must((command, _) => CommentRules.HasSingleTarget(command.RecipeId, command.PostId, command.MenuSetId))
            .WithMessage(CommentRules.TargetMessage);
        RuleFor(x => x.Text).ValidText();
    }
}

internal sealed class CreateCommentCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, CommentReader reader, Notifier notifier)
    : IRequestHandler<CreateCommentCommand, CommentDto>
{
    public async Task<CommentDto> Handle(CreateCommentCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var target = await CommentTargets.ResolveAsync(db, request.RecipeId, request.PostId, request.MenuSetId, cancellationToken);
        await CommentRules.EnsureCanWriteAsync(db, me, cancellationToken);

        Comment comment;
        Guid? repliedToId = null;
        if (request.ParentId is { } parentId)
        {
            var parent = await CommentTargets.CommentsOf(db, target).FirstOrDefaultAsync(c => c.Id == parentId, cancellationToken)
                ?? throw new NotFoundException("Коментар, на який ви відповідаєте, не знайдено.");
            var root = parent.ParentId is { } rootId
                ? await db.Comments.FirstAsync(c => c.Id == rootId, cancellationToken)
                : parent;
            comment = root.Reply(me, request.Text); // на видалений — DomainException
            repliedToId = parent.UserId; // кому саме відповіли, а не автор кореня гілки
        }
        else
        {
            comment = CommentTargets.NewComment(target, me, request.Text);
        }

        db.Comments.Add(comment);
        await notifier.CommentAddedAsync(comment, target.OwnerId, repliedToId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildOneAsync(comment.Id, target.OwnerId, cancellationToken);
    }
}

// ---------- Редагувати ----------

/// <summary>PUT /api/comments/{id} — лише автор коментаря; з'являється позначка «змінено».</summary>
public sealed record UpdateCommentCommand(Guid CommentId, string Text) : IRequest<CommentDto>;

public sealed class UpdateCommentCommandValidator : AbstractValidator<UpdateCommentCommand>
{
    public UpdateCommentCommandValidator() => RuleFor(x => x.Text).ValidText();
}

internal sealed class UpdateCommentCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, CommentReader reader)
    : IRequestHandler<UpdateCommentCommand, CommentDto>
{
    public async Task<CommentDto> Handle(UpdateCommentCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (comment, target) = await CommentRules.LoadAsync(db, request.CommentId, cancellationToken);
        if (comment.UserId != me)
        {
            throw new ForbiddenAccessException("Редагувати коментар може лише його автор.");
        }
        await CommentRules.EnsureCanWriteAsync(db, me, cancellationToken);

        comment.Edit(request.Text);
        await db.SaveChangesAsync(cancellationToken);

        // Повертаємо сам коментар без відповідей — гілку фронтенд оновлює окремим запитом
        return await reader.BuildOneAsync(comment.Id, target.OwnerId, cancellationToken);
    }
}

// ---------- Видалити ----------

/// <summary>
/// DELETE /api/comments/{id} — лише автор; м'яко («Коментар видалено»). Модератор діє через панель модерації:
/// там обов'язкова причина, запис у журналі й сповіщення автору.
/// </summary>
public sealed record DeleteCommentCommand(Guid CommentId) : IRequest;

internal sealed class DeleteCommentCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider, Notifier notifier)
    : IRequestHandler<DeleteCommentCommand>
{
    public async Task Handle(DeleteCommentCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == request.CommentId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Коментар не знайдено.");
        if (comment.UserId != me)
        {
            throw new ForbiddenAccessException("Видалити коментар може лише його автор.");
        }

        comment.Delete(timeProvider.GetUtcNow());
        await notifier.CommentDeletedAsync(comment.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- Лайк коментаря ----------

/// <summary>POST /api/comments/{id}/like — ідемпотентно.</summary>
public sealed record LikeCommentCommand(Guid CommentId) : IRequest<CommentLikeStateDto>;

/// <summary>DELETE /api/comments/{id}/like</summary>
public sealed record UnlikeCommentCommand(Guid CommentId) : IRequest<CommentLikeStateDto>;

internal sealed class LikeCommentCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<LikeCommentCommand, CommentLikeStateDto>, IRequestHandler<UnlikeCommentCommand, CommentLikeStateDto>
{
    public async Task<CommentLikeStateDto> Handle(LikeCommentCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (comment, _) = await CommentRules.LoadAsync(db, request.CommentId, cancellationToken);

        if (!await db.CommentLikes.AnyAsync(l => l.UserId == me && l.CommentId == comment.Id, cancellationToken))
        {
            db.CommentLikes.Add(new CommentLike(me, comment.Id, timeProvider.GetUtcNow()));
            await db.SaveChangesAsync(cancellationToken);
        }
        return new CommentLikeStateDto(true, await CountAsync(comment.Id, cancellationToken));
    }

    public async Task<CommentLikeStateDto> Handle(UnlikeCommentCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (comment, _) = await CommentRules.LoadAsync(db, request.CommentId, cancellationToken);

        var like = await db.CommentLikes.FirstOrDefaultAsync(l => l.UserId == me && l.CommentId == comment.Id, cancellationToken);
        if (like is not null)
        {
            db.CommentLikes.Remove(like);
            await db.SaveChangesAsync(cancellationToken);
        }
        return new CommentLikeStateDto(false, await CountAsync(comment.Id, cancellationToken));
    }

    /// <summary>Лічильник рахується на льоту (індекс за CommentId) — денормалізація тут не потрібна.</summary>
    private Task<int> CountAsync(Guid commentId, CancellationToken cancellationToken)
        => db.CommentLikes.CountAsync(l => l.CommentId == commentId, cancellationToken);
}
