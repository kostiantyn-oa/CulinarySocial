using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Feed;

/// <summary>Автор у блоці «Топ авторів»: за що він у топі та стан кнопки «Підписатися».</summary>
public sealed record TopAuthorDto(AuthorSummaryDto Author, int LikesCount, int ReviewsCount, bool IsFollowedByMe);

internal sealed record AuthorActivity(Guid AuthorId, int Likes, int Reviews);

/// <summary>
/// «Топ авторів»: лайки й відгуки на їхніх рецептах за 30 днів (рішення етапу 5).
/// Два простих GROUP BY замість підзапитів на кожного користувача; зведення — у пам'яті,
/// бо активних за місяць авторів небагато.
/// </summary>
internal static class TopAuthors
{
    public const int WindowDays = 30;

    public static async Task<IReadOnlyList<AuthorActivity>> GetAsync(
        IApplicationDbContext db, DateTimeOffset now, int count, CancellationToken cancellationToken)
    {
        var since = now.AddDays(-WindowDays);
        var recipes = PublicRecipes.Query(db);

        var likes = await db.RecipeLikes
            .Where(l => l.CreatedAt >= since)
            .Join(recipes, l => l.RecipeId, r => r.Id, (l, r) => new { r.AuthorId })
            .GroupBy(x => x.AuthorId)
            .Select(g => new { AuthorId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AuthorId, x => x.Count, cancellationToken);

        var reviews = await db.Reviews
            .Where(v => v.CreatedAt >= since)
            .Join(recipes, v => v.RecipeId, r => r.Id, (v, r) => new { r.AuthorId })
            .GroupBy(x => x.AuthorId)
            .Select(g => new { AuthorId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AuthorId, x => x.Count, cancellationToken);

        return Rank(likes, reviews, count);
    }

    /// <summary>Сума лайків і відгуків; за рівності — у кого більше відгуків (це більше зусиль, ніж лайк).</summary>
    public static IReadOnlyList<AuthorActivity> Rank(
        IReadOnlyDictionary<Guid, int> likes, IReadOnlyDictionary<Guid, int> reviews, int count)
        => likes.Keys.Union(reviews.Keys)
            .Select(id => new AuthorActivity(id, likes.GetValueOrDefault(id), reviews.GetValueOrDefault(id)))
            .OrderByDescending(a => a.Likes + a.Reviews)
            .ThenByDescending(a => a.Reviews)
            .ThenBy(a => a.AuthorId)
            .Take(count)
            .ToList();
}
