using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;

namespace CulinarySocial.Application.Features.Feed;

/// <summary>
/// «Популярне»: лайки + збереження × 2 + відгуки з фото × 3 за останні 7 днів (специфікація).
/// Рахуються дії за тиждень над будь-яким рецептом, зокрема давнім: старий рецепт може знову
/// стати популярним. Тому тут не LikesCount (він за весь час), а рядки з датою CreatedAt.
/// </summary>
internal static class Popularity
{
    public const int WindowDays = 7;
    public const int SaveWeight = 2;
    public const int PhotoReviewWeight = 3;

    /// <summary>Id рецептів за спаданням балів; рецепти без дій за тиждень не потрапляють.</summary>
    public static IQueryable<Guid> RecipeIds(IApplicationDbContext db, DateTimeOffset now)
    {
        var since = now.AddDays(-WindowDays);
        return PublicRecipes.Query(db)
            .Select(r => new
            {
                r.Id,
                r.PublishedAt,
                Score = db.RecipeLikes.Count(l => l.RecipeId == r.Id && l.CreatedAt >= since)
                    // людей, а не колекцій — так само, як SavesCount
                    + (db.CollectionRecipes.Where(x => x.RecipeId == r.Id && x.AddedAt >= since)
                        .Join(db.Collections, x => x.CollectionId, c => c.Id, (x, c) => c.UserId)
                        .Distinct().Count() * SaveWeight)
                    + (db.Reviews.Count(v => v.RecipeId == r.Id && v.CreatedAt >= since && v.Photos.Any()) * PhotoReviewWeight),
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.PublishedAt)
            .ThenBy(x => x.Id) // стабільний порядок між сторінками
            .Select(x => x.Id);
    }
}
