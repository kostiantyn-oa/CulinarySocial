using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Text;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>Slug рецепта за спільними правилами <see cref="ContentSlug"/>.</summary>
internal sealed class RecipeSlugGenerator(IApplicationDbContext db)
{
    public static string CreateBase(string title) => ContentSlug.CreateBase(title, fallback: "recipe");

    /// <summary>Чи slug уже утворений із цієї назви (borshch або borshch-3) — тоді його не чіпаємо.</summary>
    public static bool MatchesTitle(string slug, string title) => ContentSlug.Matches(slug, CreateBase(title));

    public async Task<string> GenerateAsync(string title, Guid recipeId, CancellationToken cancellationToken)
    {
        var baseSlug = CreateBase(title);
        var prefix = baseSlug + "-";

        // IgnoreQueryFilters: м'яко видалені рецепти теж тримають свій slug (унікальний індекс)
        var taken = await db.Recipes.IgnoreQueryFilters()
            .Where(r => r.Id != recipeId && (r.Slug == baseSlug || r.Slug.StartsWith(prefix)))
            .Select(r => r.Slug)
            .ToListAsync(cancellationToken);
        return ContentSlug.Pick(baseSlug, taken.ToHashSet());
    }
}
