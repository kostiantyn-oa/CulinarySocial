using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Assistant.Common;

/// <param name="Number">Номер у запиті до ШІ: коротший і надійніший за Guid</param>
/// <param name="RowId">Id рядка рецепта</param>
internal sealed record ContextIngredient(
    int Number, Guid RowId, Guid IngredientId, string Name, decimal? Amount, string? Unit, string? Note, bool IsOptional, ProductFacts Facts);

internal sealed record ContextRecipe(
    Guid Id, int Version, string Title, int Servings, IReadOnlyList<ContextIngredient> Ingredients, IReadOnlyList<string> Steps)
{
    /// <summary>Компактний JSON для запиту: лише те, що потрібно для поради, без автора й текстів «про себе».</summary>
    public object ToPayload() => new
    {
        Title,
        Servings,
        Ingredients = Ingredients.Select(i => new
        {
            N = i.Number, i.Name, Amount = i.Amount.Trim(), i.Unit, i.Note, Optional = i.IsOptional ? true : (bool?)null,
        }),
        Steps,
    };
}

/// <summary>Читає з БД усе, що потрібно сценаріям помічника.</summary>
internal sealed class AssistantContext(IApplicationDbContext db)
{
    public async Task<ContextRecipe> LoadRecipeAsync(Guid recipeId, CancellationToken cancellationToken)
    {
        await PublicRecipes.GetAsync(db, recipeId, cancellationToken); // чернетка чи прихований — 404
        var recipe = await db.Recipes.AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Include(r => r.Steps)
            .FirstAsync(r => r.Id == recipeId, cancellationToken);

        var rows = recipe.IngredientGroups.OrderBy(g => g.Order).SelectMany(g => g.Ingredients.OrderBy(i => i.Order)).ToList();
        var ids = rows.Select(r => r.IngredientId).Distinct().ToList();
        var products = (await LoadProductsAsync(db.Ingredients.Where(i => ids.Contains(i.Id)), cancellationToken)).ToDictionary(p => p.Id);
        var units = await db.Units.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Abbreviation, cancellationToken);

        var ingredients = rows
            .Where(r => products.ContainsKey(r.IngredientId))
            .Select((r, index) => new ContextIngredient(
                index + 1, r.Id, r.IngredientId, products[r.IngredientId].Name, r.Amount,
                r.UnitId is { } unitId ? units.GetValueOrDefault(unitId) : null, r.Note, r.IsOptional, products[r.IngredientId].Facts))
            .ToList();
        return new ContextRecipe(
            recipe.Id, recipe.Version, recipe.Title, recipe.Servings, ingredients, recipe.Steps.OrderBy(s => s.Order).Select(s => s.Text).ToList());
    }

    /// <summary>Затверджені продукти: ШІ обирає заміни насамперед із них, а код за ними перевіряє алергени.</summary>
    public async Task<ProductCatalog> LoadCatalogAsync(CancellationToken cancellationToken)
        => new(await LoadProductsAsync(
            db.Ingredients.Where(i => i.Status == IngredientStatus.Approved).OrderBy(i => i.Name), cancellationToken));

    public Task<List<Unit>> LoadUnitsAsync(CancellationToken cancellationToken)
        => db.Units.AsNoTracking().OrderBy(u => u.SortOrder).ToListAsync(cancellationToken);

    public async Task<EaterProfile> LoadEaterAsync(Guid userId, CancellationToken cancellationToken)
    {
        var allergens = await db.Allergens
            .Where(a => db.Users.Any(u => u.Id == userId && u.Allergens.Any(ua => ua.AllergenId == a.Id)))
            .Select(a => a.Slug)
            .ToListAsync(cancellationToken);
        var diets = await db.Users.Where(u => u.Id == userId).SelectMany(u => u.Diets).Select(d => d.Diet).ToListAsync(cancellationToken);
        return new EaterProfile(allergens, diets);
    }

    public Task<List<Guid>> LoadDislikedAsync(Guid userId, CancellationToken cancellationToken)
        => db.Users.Where(u => u.Id == userId).SelectMany(u => u.DislikedIngredients).Select(i => i.IngredientId).ToListAsync(cancellationToken);

    /// <summary>Назви алергенів для тексту запиту: «горіхи», а не «nuts».</summary>
    public Task<List<string>> LoadAllergenNamesAsync(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken)
    {
        var list = slugs.ToList();
        return db.Allergens.AsNoTracking().Where(a => list.Contains(a.Slug)).OrderBy(a => a.SortOrder).Select(a => a.Name).ToListAsync(cancellationToken);
    }

    private static async Task<List<CatalogProduct>> LoadProductsAsync(IQueryable<Ingredient> query, CancellationToken cancellationToken)
    {
        var rows = await query.AsNoTracking()
            .Select(i => new { i.Id, i.Name, i.Synonyms, i.IsVegan, i.IsVegetarian, Allergens = i.Allergens.Select(a => a.Slug).ToList() })
            .ToListAsync(cancellationToken);
        return rows.Select(i => new CatalogProduct(i.Id, i.Name, i.Synonyms, new ProductFacts(i.IsVegan, i.IsVegetarian, i.Allergens))).ToList();
    }
}
