using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Recipes.Common;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Feed;

/// <summary>Вид запису стрічки.</summary>
public enum FeedItemType
{
    Recipe,
    Post,
    MenuSet,
}

/// <summary>Запис стрічки підписок: вид + картка саме цього виду (решта — null).</summary>
public sealed record FeedItemDto(
    FeedItemType Type, DateTimeOffset PublishedAt, RecipeCardDto? Recipe = null, BlogPostCardDto? Post = null, MenuSetCardDto? Menu = null);

/// <summary>
/// Нові рецепти, пости й сети від тих, на кого я підписаний, за датою. Три джерела читаються окремими
/// простими запитами за індексами (по skip + take рядків «id + дата») і зливаються в пам'яті,
/// а картки завантажуються лише для потрібної сторінки.
/// </summary>
internal sealed class FollowingFeed(IApplicationDbContext db, RecipeCardLoader recipes, BlogPostReader posts, MenuReader menus)
{
    private sealed record Entry(FeedItemType Type, Guid Id, DateTimeOffset PublishedAt);

    public async Task<int> CountAsync(Guid userId, CancellationToken cancellationToken)
        => await PublicRecipes.Query(db).CountAsync(r => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == r.AuthorId), cancellationToken)
            + await PublicPosts.Query(db).CountAsync(p => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == p.AuthorId), cancellationToken)
            + await PublicMenus.Query(db).CountAsync(m => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == m.AuthorId), cancellationToken);

    public async Task<IReadOnlyList<FeedItemDto>> LoadAsync(Guid userId, int skip, int take, CancellationToken cancellationToken)
    {
        var limit = skip + take;
        var recipeRows = await PublicRecipes.Query(db)
            .Where(r => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == r.AuthorId))
            .OrderByDescending(r => r.PublishedAt).ThenBy(r => r.Id).Take(limit)
            .Select(r => new { r.Id, r.PublishedAt }).ToListAsync(cancellationToken);
        var postRows = await PublicPosts.Query(db)
            .Where(p => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == p.AuthorId))
            .OrderByDescending(p => p.PublishedAt).ThenBy(p => p.Id).Take(limit)
            .Select(p => new { p.Id, p.PublishedAt }).ToListAsync(cancellationToken);
        var menuRows = await PublicMenus.Query(db)
            .Where(m => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == m.AuthorId))
            .OrderByDescending(m => m.PublishedAt).ThenBy(m => m.Id).Take(limit)
            .Select(m => new { m.Id, m.PublishedAt }).ToListAsync(cancellationToken);

        // Опубліковане завжди має дату; сортування LINQ стабільне — порядок усередині джерела зберігається
        var page = recipeRows.Select(r => new Entry(FeedItemType.Recipe, r.Id, r.PublishedAt!.Value))
            .Concat(postRows.Select(p => new Entry(FeedItemType.Post, p.Id, p.PublishedAt!.Value)))
            .Concat(menuRows.Select(m => new Entry(FeedItemType.MenuSet, m.Id, m.PublishedAt!.Value)))
            .OrderByDescending(e => e.PublishedAt)
            .Skip(skip).Take(take)
            .ToList();

        List<Guid> Ids(FeedItemType type) => page.Where(e => e.Type == type).Select(e => e.Id).ToList();
        var recipeCards = (await recipes.LoadAsync(Ids(FeedItemType.Recipe), cancellationToken)).ToDictionary(c => c.Id);
        var postCards = (await posts.LoadCardsAsync(Ids(FeedItemType.Post), cancellationToken)).ToDictionary(c => c.Id);
        var menuCards = (await menus.LoadCardsAsync(Ids(FeedItemType.MenuSet), cancellationToken)).ToDictionary(c => c.Id);

        return page
            .Select(e => new FeedItemDto(
                e.Type, e.PublishedAt, recipeCards.GetValueOrDefault(e.Id), postCards.GetValueOrDefault(e.Id), menuCards.GetValueOrDefault(e.Id)))
            .Where(i => i.Recipe is not null || i.Post is not null || i.Menu is not null)
            .ToList();
    }
}
