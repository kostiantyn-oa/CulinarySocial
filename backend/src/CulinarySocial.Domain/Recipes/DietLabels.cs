using CulinarySocial.Domain.Dictionaries;

namespace CulinarySocial.Domain.Recipes;

/// <summary>
/// Мітки дієт і алергени рецепта. Розраховуються з довідника, автор їх не ставить вручну (специфікація).
/// Рецепт веганський, лише якщо ВСІ інгредієнти веганські; «без глютену» — якщо жоден не містить глютену.
/// Необов'язкові інгредієнти теж враховуються: алергік має знати, що в рецепті може бути горіх.
/// </summary>
public sealed record DietLabels(
    bool IsVegan,
    bool IsVegetarian,
    bool IsGlutenFree,
    bool IsLactoseFree,
    IReadOnlyList<string> AllergenSlugs)
{
    public static readonly DietLabels None = new(false, false, false, false, []);

    public static DietLabels Calculate(IReadOnlyCollection<IngredientFacts> ingredients)
    {
        if (ingredients.Count == 0)
        {
            return None;
        }

        var allergens = ingredients.SelectMany(i => i.AllergenSlugs).Distinct().Order().ToList();
        return new DietLabels(
            IsVegan: ingredients.All(i => i.IsVegan),
            IsVegetarian: ingredients.All(i => i.IsVegetarian),
            IsGlutenFree: !allergens.Contains(Allergen.GlutenSlug),
            IsLactoseFree: !allergens.Contains(Allergen.MilkSlug),
            AllergenSlugs: allergens);
    }
}
