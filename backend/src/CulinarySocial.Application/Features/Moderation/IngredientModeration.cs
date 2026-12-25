using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Moderation;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

/// <param name="RecipesCount">У скількох рецептах автор уже використав пропозицію</param>
public sealed record PendingIngredientDto(Guid Id, string Name, AuthorSummaryDto? SuggestedBy, int RecipesCount, DateTimeOffset CreatedAt);

/// <summary>GET /api/moderation/ingredients — пропозиції авторів, давніші першими.</summary>
public sealed record GetPendingIngredientsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<PendingIngredientDto>>;

public sealed class GetPendingIngredientsQueryValidator : AbstractValidator<GetPendingIngredientsQuery>
{
    public GetPendingIngredientsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>Повна картка інгредієнта: на цих прапорцях тримаються мітки дієт і алергени рецептів.</summary>
public sealed record IngredientInput(
    string Name, Guid CategoryId, bool IsVegan, bool IsVegetarian, bool IsBasic, IReadOnlyList<Guid> AllergenIds, IReadOnlyList<string> Synonyms);

public sealed class IngredientInputValidator : AbstractValidator<IngredientInput>
{
    public IngredientInputValidator()
    {
        RuleFor(x => x.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Вкажіть назву інгредієнта.")
            .MaximumLength(DictionaryConstraints.NameMaxLength).WithMessage($"Назва — не більше {DictionaryConstraints.NameMaxLength} символів.");
        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Оберіть категорію.");
        RuleFor(x => x.AllergenIds).NotNull();
        RuleFor(x => x.Synonyms).NotNull()
            .Must(s => s is null || s.Count <= DictionaryConstraints.MaxSynonyms).WithMessage($"Синонімів — не більше {DictionaryConstraints.MaxSynonyms}.");
    }
}

/// <summary>POST /api/moderation/ingredients/{id}/approve — модератор заповнює те, чого автор не знав.</summary>
public sealed record ApproveIngredientCommand(Guid Id, IngredientInput Ingredient) : IRequest;

public sealed class ApproveIngredientCommandValidator : AbstractValidator<ApproveIngredientCommand>
{
    public ApproveIngredientCommandValidator() => RuleFor(x => x.Ingredient).NotNull().SetValidator(new IngredientInputValidator());
}

/// <summary>POST /api/moderation/ingredients/{id}/reject</summary>
public sealed record RejectIngredientCommand(Guid Id, string? Reason) : IRequest;

public sealed class RejectIngredientCommandValidator : AbstractValidator<RejectIngredientCommand>
{
    public RejectIngredientCommandValidator() => RuleFor(x => x.Reason).ValidReason();
}

/// <summary>POST /api/moderation/ingredients/{id}/merge — це той самий продукт, що вже є в довіднику.</summary>
public sealed record MergeIngredientCommand(Guid Id, Guid TargetId) : IRequest;

/// <summary>Застосовує картку до інгредієнта — спільно для схвалення й адмінки.</summary>
internal sealed class IngredientWriter(IApplicationDbContext db)
{
    public async Task ApplyAsync(Ingredient ingredient, IngredientInput input, CancellationToken cancellationToken)
    {
        var name = Ingredient.NormalizeName(input.Name).ToLowerInvariant();
        if (await db.Ingredients.AnyAsync(i => i.Id != ingredient.Id && i.Name.ToLower() == name, cancellationToken))
        {
            throw new ConflictException("Інгредієнт із такою назвою вже є.");
        }
        if (!await db.IngredientCategories.AnyAsync(c => c.Id == input.CategoryId, cancellationToken))
        {
            throw new ValidationException([new ValidationFailure("Ingredient.CategoryId", "Невідома категорія.")]);
        }
        var allergenIds = input.AllergenIds.Distinct().ToList();
        var allergens = await db.Allergens.Where(a => allergenIds.Contains(a.Id)).ToListAsync(cancellationToken);
        if (allergens.Count != allergenIds.Count)
        {
            throw new ValidationException([new ValidationFailure("Ingredient.AllergenIds", "Невідомий алерген.")]);
        }

        ingredient.Rename(input.Name);
        ingredient.SetCategory(input.CategoryId);
        ingredient.SetDietFlags(input.IsVegan, input.IsVegetarian, input.IsBasic);
        ingredient.SetAllergens(allergens);
        ingredient.SetSynonyms(input.Synonyms);
    }
}

internal sealed class IngredientModerationHandler(
    IApplicationDbContext db, IngredientWriter writer, RecipeDietRefresher diets, Moderator moderator, Notifier notifier, RecipeCardLoader loader)
    : IRequestHandler<GetPendingIngredientsQuery, PagedResult<PendingIngredientDto>>, IRequestHandler<ApproveIngredientCommand>,
      IRequestHandler<RejectIngredientCommand>, IRequestHandler<MergeIngredientCommand>
{
    public async Task<PagedResult<PendingIngredientDto>> Handle(GetPendingIngredientsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Ingredients.AsNoTracking().Where(i => i.Status == IngredientStatus.Pending);
        var total = await query.CountAsync(cancellationToken);
        var page = await query.OrderBy(i => i.CreatedAt).ThenBy(i => i.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(i => new
            {
                i.Id, i.Name, i.SuggestedByUserId, i.CreatedAt,
                Recipes = db.Recipes.Count(r => r.IngredientGroups.Any(g => g.Ingredients.Any(x => x.IngredientId == i.Id))),
            })
            .ToListAsync(cancellationToken);
        var authors = await loader.LoadActiveAuthorsAsync(page.Select(i => i.SuggestedByUserId).OfType<Guid>().Distinct().ToList(), cancellationToken);
        return new PagedResult<PendingIngredientDto>(
            page.Select(i => new PendingIngredientDto(
                i.Id, i.Name, i.SuggestedByUserId is { } id ? authors.GetValueOrDefault(id) : null, i.Recipes, i.CreatedAt)).ToList(),
            request.Page, request.PageSize, total);
    }

    public async Task Handle(ApproveIngredientCommand request, CancellationToken cancellationToken)
    {
        var ingredient = await LoadPendingAsync(request.Id, cancellationToken);
        await writer.ApplyAsync(ingredient, request.Ingredient, cancellationToken);
        ingredient.Approve(request.Ingredient.CategoryId);

        // Доти рецепти з пропозицією вважалися невеганськими й без алергенів
        await diets.RefreshAsync(await diets.LoadRecipesAsync(ingredient.Id, cancellationToken), ingredient, cancellationToken);
        moderator.Log(ModerationActionType.IngredientApproved, ModerationTargetType.Ingredient, ingredient.Id, ingredient.Name, null);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>З рецептів відхилене не зникає (автор мусить сам обрати заміну), тому сповіщаємо його з причиною.</summary>
    public async Task Handle(RejectIngredientCommand request, CancellationToken cancellationToken)
    {
        var ingredient = await LoadPendingAsync(request.Id, cancellationToken);
        ingredient.Reject();
        moderator.Log(ModerationActionType.IngredientRejected, ModerationTargetType.Ingredient, ingredient.Id, ingredient.Name, request.Reason);
        if (ingredient.SuggestedByUserId is { } authorId)
        {
            notifier.UserModerated(Domain.Notifications.NotificationType.IngredientRejected, authorId, $"«{ingredient.Name}». {request.Reason!.Trim()}");
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Усі місця, де вже вжито пропозицію, переходять на наявний інгредієнт; її назва стає його синонімом.</summary>
    public async Task Handle(MergeIngredientCommand request, CancellationToken cancellationToken)
    {
        var ingredient = await LoadPendingAsync(request.Id, cancellationToken);
        var target = await db.Ingredients.Include(i => i.Allergens)
                .FirstOrDefaultAsync(i => i.Id == request.TargetId && i.Status == IngredientStatus.Approved, cancellationToken)
            ?? throw new NotFoundException("Інгредієнт, з яким об'єднуємо, не знайдено.");

        ingredient.MergeInto(target.Id);
        target.SetSynonyms(target.Synonyms.Append(ingredient.Name));

        var recipes = await diets.LoadRecipesAsync(ingredient.Id, cancellationToken);
        foreach (var recipe in recipes)
        {
            recipe.ReplaceIngredient(ingredient.Id, target.Id);
            recipe.MarkEdited(); // нова версія: старі відповіді помічника з кешу вже не підходять
        }
        await diets.RefreshAsync(recipes, target, cancellationToken);

        (await db.ShoppingListItems.Where(i => i.IngredientId == ingredient.Id).ToListAsync(cancellationToken))
            .ForEach(i => i.ReplaceIngredient(target.Id));
        (await db.RecipeAdaptations.Include(a => a.Replacements).Where(a => a.Replacements.Any(r => r.NewIngredientId == ingredient.Id)).ToListAsync(cancellationToken))
            .ForEach(a => a.ReplaceIngredient(ingredient.Id, target.Id));
        (await db.Users.Include(u => u.DislikedIngredients).Where(u => u.DislikedIngredients.Any(d => d.IngredientId == ingredient.Id)).ToListAsync(cancellationToken))
            .ForEach(u => u.ReplaceDislikedIngredient(ingredient.Id, target.Id));

        moderator.Log(ModerationActionType.IngredientMerged, ModerationTargetType.Ingredient, ingredient.Id, ingredient.Name, $"Об'єднано з «{target.Name}»");
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Ingredient> LoadPendingAsync(Guid id, CancellationToken cancellationToken)
    {
        var ingredient = await db.Ingredients.Include(i => i.Allergens).FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException("Інгредієнт не знайдено.");
        return ingredient.Status == IngredientStatus.Pending ? ingredient : throw new ConflictException("Цю пропозицію вже розглянуто.");
    }
}
