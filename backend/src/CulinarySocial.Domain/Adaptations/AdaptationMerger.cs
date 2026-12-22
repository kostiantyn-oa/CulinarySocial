using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Domain.Adaptations;

/// <param name="Row">Рядок оригіналу</param>
/// <param name="IngredientId">Що справді йде у страву: заміна або сам інгредієнт</param>
/// <param name="Quantity">Кількість на порції версії</param>
/// <param name="OriginalQuantity">Скільки було б оригінального продукту на ті самі порції</param>
public sealed record MergedIngredient(
    RecipeIngredient Row, Guid IngredientId, ScaledQuantity Quantity, ScaledQuantity OriginalQuantity, bool IsReplaced, string? Comment);

/// <summary>
/// Накладає «Мою версію» на поточний рецепт. Оригінал масштабується від порцій рецепта, заміни — від порцій,
/// на які їх порадив помічник: якщо автор потім змінить порції, обидві частини лишаться правильними.
/// </summary>
public static class AdaptationMerger
{
    /// <returns>За id рядка рецепта</returns>
    public static IReadOnlyDictionary<Guid, MergedIngredient> Merge(RecipeAdaptation adaptation, Recipe recipe, IReadOnlyCollection<Unit> units)
    {
        var originalFactor = QuantityScaler.Factor(recipe.Servings, adaptation.Servings);
        var replacementFactor = QuantityScaler.Factor(adaptation.BaseServings, adaptation.Servings);
        var replacements = adaptation.Replacements
            .Where(r => r.OriginalRecipeIngredientId.HasValue)
            .ToDictionary(r => r.OriginalRecipeIngredientId!.Value);

        return recipe.AllIngredients.ToDictionary(row => row.Id, row =>
        {
            var original = Scale(row.Amount, row.UnitId, originalFactor);
            return replacements.TryGetValue(row.Id, out var r)
                ? new MergedIngredient(row, r.NewIngredientId, Scale(r.Amount, r.UnitId, replacementFactor), original, true, r.Comment)
                : new MergedIngredient(row, row.IngredientId, original, original, false, null);
        });

        // Ті самі порції — кількість автора як є, без «кухонного» округлення
        ScaledQuantity Scale(decimal? amount, Guid? unitId, decimal factor)
            => factor == 1m
                ? new ScaledQuantity(amount, unitId, null)
                : QuantityScaler.Scale(amount, units.FirstOrDefault(u => u.Id == unitId), factor, units);
    }
}
