using CulinarySocial.Domain.Dictionaries;

namespace CulinarySocial.Domain.Recipes;

/// <summary>Те, що рецепт «знає» про інгредієнт довідника для розрахунку міток дієт і алергенів.</summary>
public sealed record IngredientFacts(Guid IngredientId, bool IsVegan, bool IsVegetarian, IReadOnlyCollection<string> AllergenSlugs)
{
    public static IngredientFacts From(Ingredient ingredient)
        => new(ingredient.Id, ingredient.IsVegan, ingredient.IsVegetarian, ingredient.Allergens.Select(a => a.Slug).ToList());
}
