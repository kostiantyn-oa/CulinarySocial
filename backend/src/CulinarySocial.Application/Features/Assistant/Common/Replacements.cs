using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Features.Assistant.Common;

/// <summary>Одна заміна у відповіді ШІ — ще не перевірена.</summary>
internal sealed record AiReplacement(string? Name, decimal? Amount, string? Unit, string? Effect);

/// <summary>Заміна, перевірена кодом.</summary>
/// <param name="IngredientId">null — продукту немає в довіднику: алергени невідомі, у «Мою версію» зберегти не можна</param>
/// <param name="Effect">Як зміняться смак і текстура</param>
/// <param name="AllergenSlugs">Алергени продукту — показуємо завжди, навіть якщо їх немає в профілі</param>
/// <param name="ViolatesDiet">Не відповідає дієті з харчового профілю</param>
public sealed record ReplacementDto(
    string Name, Guid? IngredientId, decimal? Amount, UnitRefDto? Unit, string Effect, IReadOnlyList<string> AllergenSlugs, bool ViolatesDiet);

/// <summary>
/// Перевірка замін, які запропонував ШІ (специфікація): зіставити з довідником, відкинути ті,
/// що містять алерген користувача, решту — позначити. Останнє слово завжди за кодом.
/// </summary>
internal sealed class ReplacementChecker(ProductCatalog catalog, IReadOnlyCollection<Unit> units, EaterProfile eater)
{
    private const int NameMaxLength = 100;
    private const int EffectMaxLength = 500;

    /// <summary>Чи можна взагалі показати таку відповідь: назва, пояснення й відома одиниця.</summary>
    public bool IsUsable(AiReplacement? replacement)
        => replacement is not null
            && !string.IsNullOrWhiteSpace(replacement.Name) && replacement.Name.Length <= NameMaxLength
            && !string.IsNullOrWhiteSpace(replacement.Effect) && replacement.Effect.Length <= EffectMaxLength
            && (replacement.Amount is null || (replacement.Amount is > 0 and <= RecipeConstraints.MaxAmount && FindUnit(replacement.Unit) is not null));

    /// <param name="isAcceptable">Додаткова умова сценарію для продукту з довідника</param>
    /// <returns>null — заміну відкинуто</returns>
    public ReplacementDto? Check(AiReplacement replacement, Func<CatalogProduct, bool> isAcceptable)
    {
        if (!IsUsable(replacement))
        {
            return null;
        }

        var product = catalog.Find(replacement.Name!);
        if (product is not null && (DietRules.ContainsAllergen(product.Facts, eater) || !isAcceptable(product)))
        {
            return null;
        }

        var unit = replacement.Amount is null ? null : FindUnit(replacement.Unit);
        return new ReplacementDto(
            product?.Name ?? Ingredient.NormalizeName(replacement.Name!),
            product?.Id,
            replacement.Amount is { } amount ? Math.Round(amount, 3).Trim() : null,
            unit is null ? null : new UnitRefDto(unit.Id, unit.Name, unit.Abbreviation),
            replacement.Effect!.Trim(),
            product?.Facts.AllergenSlugs.ToList() ?? [],
            product is not null && !DietRules.IsSuitable(AdaptationDiet.MyProfile, product.Facts, eater));
    }

    /// <summary>«ст.л.», «ст. л.», «столова ложка» — те саме.</summary>
    private Unit? FindUnit(string? text)
    {
        var key = Key(text);
        return key.Length == 0 ? null : units.FirstOrDefault(u => Key(u.Abbreviation) == key || Key(u.Name) == key);

        static string Key(string? value) => (value ?? string.Empty).Replace(" ", "").Replace(".", "").ToLowerInvariant();
    }
}
