using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Domain.Assistant;

/// <summary>Під що адаптуємо рецепт.</summary>
public enum AdaptationDiet
{
    Vegan,
    Vegetarian,
    GlutenFree,
    LactoseFree,
    /// <summary>Пісна — ті самі правила, що й веганська (рішення етапу 7)</summary>
    Lenten,
    /// <summary>Легша — калорійності в довіднику немає, тож інгредієнти обирає ШІ (до трьох)</summary>
    Lighter,
    /// <summary>За харчовим профілем користувача: його алергени й дієти (кнопка на банері рецепта)</summary>
    MyProfile,
}

/// <summary>Те, що треба знати про продукт, щоб перевірити його на дієту й алергени.</summary>
public sealed record ProductFacts(bool IsVegan, bool IsVegetarian, IReadOnlyCollection<string> AllergenSlugs);

/// <summary>Алергени (коди) і дієти користувача.</summary>
public sealed record EaterProfile(IReadOnlyCollection<string> AllergenSlugs, IReadOnlyCollection<Diet> Diets)
{
    public static readonly EaterProfile Empty = new([], []);
    public bool IsEmpty => AllergenSlugs.Count == 0 && Diets.Count == 0;
}

/// <summary>
/// Що не підходить під дієту, вирішує код за прапорцями довідника, а не ШІ (специфікація):
/// тими самими правилами перевіряються й запропоновані заміни.
/// </summary>
public static class DietRules
{
    public static bool IsSuitable(AdaptationDiet diet, ProductFacts product, EaterProfile eater) => diet switch
    {
        AdaptationDiet.Vegan or AdaptationDiet.Lenten => product.IsVegan,
        AdaptationDiet.Vegetarian => product.IsVegetarian,
        AdaptationDiet.GlutenFree => !product.AllergenSlugs.Contains(Allergen.GlutenSlug),
        AdaptationDiet.LactoseFree => !product.AllergenSlugs.Contains(Allergen.MilkSlug),
        AdaptationDiet.Lighter => true,
        AdaptationDiet.MyProfile => !ContainsAllergen(product, eater) && eater.Diets.All(d => IsSuitable(ToAdaptation(d), product, eater)),
        _ => throw new ArgumentOutOfRangeException(nameof(diet)),
    };

    /// <summary>Чи містить продукт алерген користувача — перевіряється завжди, за будь-якої дієти.</summary>
    public static bool ContainsAllergen(ProductFacts product, EaterProfile eater)
        => product.AllergenSlugs.Any(eater.AllergenSlugs.Contains);

    private static AdaptationDiet ToAdaptation(Diet diet) => diet switch
    {
        Diet.Vegan => AdaptationDiet.Vegan,
        Diet.Vegetarian => AdaptationDiet.Vegetarian,
        Diet.GlutenFree => AdaptationDiet.GlutenFree,
        Diet.LactoseFree => AdaptationDiet.LactoseFree,
        _ => throw new ArgumentOutOfRangeException(nameof(diet)),
    };
}
