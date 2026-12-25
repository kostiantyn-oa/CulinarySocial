using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Dictionaries;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Admin;

public sealed record AdminIngredientDto(
    Guid Id, string Name, Guid? CategoryId, bool IsVegan, bool IsVegetarian, bool IsBasic, IReadOnlyList<Guid> AllergenIds,
    IReadOnlyList<string> Synonyms, int RecipesCount);

/// <summary>GET /api/admin/dictionaries/ingredients?q=&amp;categoryId=&amp;page= — затверджені; пропозиції — у панелі модерації.</summary>
public sealed record GetAdminIngredientsQuery(string? Q = null, Guid? CategoryId = null, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<AdminIngredientDto>>;

public sealed class GetAdminIngredientsQueryValidator : AbstractValidator<GetAdminIngredientsQuery>
{
    public GetAdminIngredientsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>POST /api/admin/dictionaries/ingredients, PUT …/{id} (Id = null — новий)</summary>
public sealed record SaveIngredientCommand(Guid? Id, IngredientInput Ingredient) : IRequest<Guid>;

public sealed class SaveIngredientCommandValidator : AbstractValidator<SaveIngredientCommand>
{
    public SaveIngredientCommandValidator() => RuleFor(x => x.Ingredient).NotNull().SetValidator(new IngredientInputValidator());
}

/// <summary>DELETE /api/admin/dictionaries/ingredients/{id}</summary>
public sealed record DeleteIngredientCommand(Guid Id) : IRequest;

internal sealed class AdminIngredientsHandler(
    IApplicationDbContext db, IIngredientSearch ingredientSearch, IngredientWriter writer, RecipeDietRefresher diets)
    : IRequestHandler<GetAdminIngredientsQuery, PagedResult<AdminIngredientDto>>, IRequestHandler<SaveIngredientCommand, Guid>,
      IRequestHandler<DeleteIngredientCommand>
{
    public async Task<PagedResult<AdminIngredientDto>> Handle(GetAdminIngredientsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Ingredients.AsNoTracking().Where(i => i.Status == IngredientStatus.Approved);
        if (request.CategoryId is { } categoryId)
        {
            query = query.Where(i => i.CategoryId == categoryId);
        }
        var q = request.Q?.Trim() ?? string.Empty;
        query = q.Length == 0 ? query.OrderBy(i => i.Name) : ingredientSearch.FilterAndRank(query, q);

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(i => new
            {
                i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Synonyms,
                Allergens = i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Id).ToList(),
                Recipes = db.Recipes.Count(r => r.IngredientGroups.Any(g => g.Ingredients.Any(x => x.IngredientId == i.Id))),
            })
            .ToListAsync(cancellationToken);
        return new PagedResult<AdminIngredientDto>(
            rows.Select(i => new AdminIngredientDto(
                i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Allergens, i.Synonyms, i.Recipes)).ToList(),
            request.Page, request.PageSize, total);
    }

    public async Task<Guid> Handle(SaveIngredientCommand request, CancellationToken cancellationToken)
        => request.Id is { } id
            ? await UpdateAsync(id, request.Ingredient, cancellationToken)
            : await CreateAsync(request.Ingredient, cancellationToken);

    private async Task<Guid> UpdateAsync(Guid id, IngredientInput input, CancellationToken cancellationToken)
    {
        var ingredient = await LoadAsync(id, cancellationToken);
        await writer.ApplyAsync(ingredient, input, cancellationToken);
        await RefreshRecipesAsync(ingredient, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return id;
    }

    private async Task<Guid> CreateAsync(IngredientInput input, CancellationToken cancellationToken)
    {
        var name = Ingredient.NormalizeName(input.Name).ToLowerInvariant();
        var existing = await db.Ingredients.Include(i => i.Allergens).FirstOrDefaultAsync(i => i.Name.ToLower() == name, cancellationToken);
        switch (existing?.Status)
        {
            // Назва в довіднику унікальна, тож відхилену колись пропозицію повертаємо, а не створюємо двійника
            case IngredientStatus.Rejected:
                await writer.ApplyAsync(existing, input, cancellationToken);
                existing.Reinstate(input.CategoryId);
                await RefreshRecipesAsync(existing, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                return existing.Id;
            case IngredientStatus.Pending:
                throw new ConflictException("Цей інгредієнт уже запропонував автор: схваліть його в панелі модерації.");
            case IngredientStatus.Merged:
                throw new ConflictException("Цю назву вже об'єднано з іншим інгредієнтом: вона є серед його синонімів.");
        }

        var ingredient = Ingredient.Create(input.Name, input.CategoryId, input.IsVegan, input.IsVegetarian, input.IsBasic);
        await writer.ApplyAsync(ingredient, input, cancellationToken);
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync(cancellationToken);
        return ingredient.Id;
    }

    public async Task Handle(DeleteIngredientCommand request, CancellationToken cancellationToken)
    {
        var id = request.Id;
        var ingredient = await LoadAsync(id, cancellationToken);
        // Разом із видаленими рецептами: їхні рядки теж посилаються на інгредієнт
        var used = await db.RecipeIngredients.AnyAsync(i => i.IngredientId == id, cancellationToken)
            || await db.ShoppingListItems.AnyAsync(i => i.IngredientId == id, cancellationToken)
            || await db.RecipeAdaptations.AnyAsync(a => a.Replacements.Any(r => r.NewIngredientId == id), cancellationToken)
            || await db.Ingredients.AnyAsync(i => i.MergedIntoId == id, cancellationToken);
        if (used)
        {
            throw new ConflictException("Видалити не можна: інгредієнт є в рецептах, списках покупок або з ним об'єднано інші. Його можна перейменувати.");
        }

        db.Ingredients.Remove(ingredient);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Прапорці й алергени денормалізовано в рецептах, тож після правки довідника мітки перераховуються одразу.</summary>
    private async Task RefreshRecipesAsync(Ingredient ingredient, CancellationToken cancellationToken)
        => await diets.RefreshAsync(await diets.LoadRecipesAsync(ingredient.Id, cancellationToken), ingredient, cancellationToken);

    private async Task<Ingredient> LoadAsync(Guid id, CancellationToken cancellationToken)
        => await db.Ingredients.Include(i => i.Allergens).FirstOrDefaultAsync(i => i.Id == id && i.Status == IngredientStatus.Approved, cancellationToken)
            ?? throw new NotFoundException("Інгредієнт не знайдено.");
}
