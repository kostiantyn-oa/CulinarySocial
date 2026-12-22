using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Adaptations;

/// <summary>Читає версії та накладає збережені зміни на поточний оригінал.</summary>
internal sealed class AdaptationReader(IApplicationDbContext db, RecipeCardLoader loader)
{
    /// <summary>Чужа версія «не існує» — 404: сам факт її наявності теж приватний.</summary>
    public async Task<RecipeAdaptation> GetOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken)
        => await db.RecipeAdaptations.Include(a => a.Replacements)
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Версію рецепта не знайдено.");

    public async Task<IReadOnlyList<AdaptationSummaryDto>> ListAsync(Guid userId, Guid? recipeId, CancellationToken cancellationToken)
    {
        var rows = await db.RecipeAdaptations.AsNoTracking()
            .Where(a => a.UserId == userId && (recipeId == null || a.RecipeId == recipeId))
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new { a.Id, a.Title, a.Servings, a.RecipeId, a.BaseRecipeVersion, a.CreatedAt, Count = a.Replacements.Count })
            .ToListAsync(cancellationToken);

        var recipeIds = rows.Select(r => r.RecipeId).Distinct().ToList();
        // лише видимі рецепти: видалений чи прихований оригінал у списку позначається як недоступний
        var versions = await PublicRecipes.Query(db).AsNoTracking()
            .Where(r => recipeIds.Contains(r.Id))
            .Select(r => new { r.Id, r.Version })
            .ToListAsync(cancellationToken);
        var versionById = versions.ToDictionary(v => v.Id, v => v.Version);
        var recipes = (await loader.LoadAsync(versionById.Keys.ToList(), cancellationToken)).ToDictionary(c => c.Id, ToOriginal);

        return rows.Select(a => new AdaptationSummaryDto(
            a.Id, a.Title, a.Servings, a.Count,
            versionById.TryGetValue(a.RecipeId, out var version) && version > a.BaseRecipeVersion,
            a.CreatedAt,
            recipes.GetValueOrDefault(a.RecipeId))).ToList();
    }

    public async Task<AdaptationDetailDto> BuildAsync(RecipeAdaptation adaptation, CancellationToken cancellationToken)
    {
        var recipe = await PublicRecipes.Query(db).AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Include(r => r.Steps)
            .FirstOrDefaultAsync(r => r.Id == adaptation.RecipeId, cancellationToken);

        var rows = recipe?.IngredientGroups.SelectMany(g => g.Ingredients).ToList() ?? [];
        var ids = rows.Select(r => r.IngredientId).Concat(adaptation.Replacements.Select(r => r.NewIngredientId)).Distinct().ToList();
        var ingredients = await db.Ingredients.AsNoTracking().Include(i => i.Allergens)
            .Where(i => ids.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, cancellationToken);
        var units = await db.Units.AsNoTracking().ToListAsync(cancellationToken);
        UnitRefDto? UnitRef(Guid? id) => units.Find(u => u.Id == id) is { } u ? new UnitRefDto(u.Id, u.Name, u.Abbreviation) : null;

        var saved = adaptation.Replacements
            .Where(r => ingredients.ContainsKey(r.NewIngredientId))
            .Select(r => new SavedReplacementDto(
                r.OriginalRecipeIngredientId, r.NewIngredientId, ingredients[r.NewIngredientId].Name, r.Amount.Trim(), UnitRef(r.UnitId), r.Comment))
            .ToList();
        if (recipe is null)
        {
            return new AdaptationDetailDto(
                adaptation.Id, adaptation.Title, adaptation.Notes, adaptation.Servings, adaptation.BaseServings,
                false, adaptation.CreatedAt, null, [], [], null, saved);
        }

        var merged = AdaptationMerger.Merge(adaptation, recipe, units);
        var groups = recipe.IngredientGroups.OrderBy(g => g.Order)
            .Select(g => new AdaptedGroupDto(
                g.Id,
                g.Title,
                g.Ingredients.OrderBy(i => i.Order)
                    .Select(i => merged[i.Id])
                    .Where(m => ingredients.ContainsKey(m.IngredientId) && ingredients.ContainsKey(m.Row.IngredientId))
                    .Select(m => new AdaptedIngredientViewDto(
                        m.Row.Id,
                        ingredients[m.IngredientId].Name,
                        m.Quantity.Amount.Trim(),
                        UnitRef(m.Quantity.UnitId),
                        m.Quantity.ExactAmount.Trim(),
                        m.IsReplaced ? null : m.Row.Note, // «розтоплене» стосувалося масла, а не заміни
                        m.Row.IsOptional,
                        ingredients[m.IngredientId].Allergens.Select(a => a.Slug).ToList(),
                        m.IsReplaced
                            ? new ReplacedIngredientDto(ingredients[m.Row.IngredientId].Name, m.OriginalQuantity.Amount.Trim(), UnitRef(m.OriginalQuantity.UnitId))
                            : null,
                        m.Comment))
                    .ToList()))
            .ToList();

        var labels = DietLabels.Calculate(merged.Values
            .Select(m => m.IngredientId).Distinct()
            .Where(ingredients.ContainsKey)
            .Select(id => IngredientFacts.From(ingredients[id]))
            .ToList());

        var steps = recipe.Steps.OrderBy(s => s.Order).ToList();
        var media = await loader.LoadMediaAsync(steps.Where(s => s.ImageId.HasValue).Select(s => s.ImageId!.Value).ToList(), cancellationToken);
        var card = (await loader.LoadAsync([recipe.Id], cancellationToken))[0];

        return new AdaptationDetailDto(
            adaptation.Id, adaptation.Title, adaptation.Notes, adaptation.Servings, adaptation.BaseServings,
            adaptation.IsOutdated(recipe.Version), adaptation.CreatedAt, ToOriginal(card), groups,
            steps.Select((s, index) => new RecipeStepViewDto(
                s.Id, index + 1, s.Text, s.ImageId is { } imageId ? media.GetValueOrDefault(imageId) : null, s.TimerSeconds)).ToList(),
            new AdaptationLabelsDto(labels.IsVegan, labels.IsVegetarian, labels.IsGlutenFree, labels.IsLactoseFree, labels.AllergenSlugs),
            saved);
    }

    private static OriginalRecipeDto ToOriginal(RecipeCardDto c) => new(c.Id, c.Slug, c.Title, c.Cover, c.Author, c.Servings);
}
