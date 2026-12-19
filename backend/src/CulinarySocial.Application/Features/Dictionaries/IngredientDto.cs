using CulinarySocial.Domain.Dictionaries;

namespace CulinarySocial.Application.Features.Dictionaries;

/// <param name="MatchedSynonym">Якщо знайдено за синонімом — який саме («бульба» → Картопля)</param>
/// <param name="Allergens">Коди алергенів: gluten, milk…</param>
public sealed record IngredientDto(
    Guid Id,
    string Name,
    Guid? CategoryId,
    bool IsVegan,
    bool IsVegetarian,
    bool IsBasic,
    IngredientStatus Status,
    IReadOnlyList<string> Allergens,
    string? MatchedSynonym = null);
