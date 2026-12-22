using CulinarySocial.Domain.Assistant;

namespace CulinarySocial.Application.Features.Assistant.Common;

internal static class CacheKeys
{
    /// <summary>Рецепт + версія + алергени й дієти + параметри. Порядок алергенів не впливає на ключ.</summary>
    public static string For(ContextRecipe recipe, EaterProfile? eater, params object[] parameters)
        => string.Join('|',
            recipe.Id,
            recipe.Version,
            string.Join(',', (eater?.AllergenSlugs ?? []).Order(StringComparer.Ordinal)),
            string.Join(',', (eater?.Diets ?? []).Order()),
            string.Join('|', parameters));
}
