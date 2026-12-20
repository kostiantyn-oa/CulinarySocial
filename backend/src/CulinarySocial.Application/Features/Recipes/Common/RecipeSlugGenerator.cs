using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Slug із назви транслітом: «Борщ полтавський» → borshch-poltavskyi; зайнято → -2, -3…
/// new та edit зарезервовані — збігаються з маршрутами /recipes/new і /recipes/:id/edit.
/// </summary>
internal sealed class RecipeSlugGenerator(IApplicationDbContext db)
{
    private const int MaxBaseLength = 150;
    private static readonly HashSet<string> Reserved = ["new", "edit"];

    public static string CreateBase(string title)
    {
        var slug = Transliteration.Slugify(title);
        if (slug.Length == 0)
        {
            slug = "recipe"; // назва без літер, які можна транслітерувати
        }
        if (slug.Length > MaxBaseLength)
        {
            slug = slug[..MaxBaseLength].TrimEnd('-');
        }
        return slug;
    }

    /// <summary>Чи slug уже утворений із цієї назви (borshch або borshch-3) — тоді його не чіпаємо.</summary>
    public static bool MatchesTitle(string slug, string title)
    {
        var baseSlug = CreateBase(title);
        return slug == baseSlug
            || (slug.StartsWith(baseSlug + "-", StringComparison.Ordinal) && int.TryParse(slug[(baseSlug.Length + 1)..], out _));
    }

    public async Task<string> GenerateAsync(string title, Guid recipeId, CancellationToken cancellationToken)
    {
        var baseSlug = CreateBase(title);
        var prefix = baseSlug + "-";

        // IgnoreQueryFilters: м'яко видалені рецепти теж тримають свій slug (унікальний індекс)
        var taken = (await db.Recipes.IgnoreQueryFilters()
                .Where(r => r.Id != recipeId && (r.Slug == baseSlug || r.Slug.StartsWith(prefix)))
                .Select(r => r.Slug)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        if (!Reserved.Contains(baseSlug) && !taken.Contains(baseSlug))
        {
            return baseSlug;
        }

        for (var n = 2; ; n++)
        {
            var candidate = $"{baseSlug}-{n}";
            if (!taken.Contains(candidate) && candidate.Length <= RecipeConstraints.SlugMaxLength)
            {
                return candidate;
            }
        }
    }
}
