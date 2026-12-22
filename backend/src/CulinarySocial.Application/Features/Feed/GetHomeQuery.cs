using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Feed;

/// <summary>
/// Головна одним запитом: сторінка малюється відразу, без окремого індикатора на кожен блок.
/// Сети меню й блоги додадуться на етапі 8. Порожній блок фронтенд не показує.
/// </summary>
/// <param name="FromFollowing">«Нове від ваших підписок»; null — гість</param>
/// <param name="PopularThisWeek">За формулою стрічки «Популярне»</param>
/// <param name="Signature">Фірмові рецепти кухарів (позначка з'явиться на етапі 8)</param>
/// <param name="NewRecipes">«Нове від кухарів»; доки кухарів немає — просто нові рецепти</param>
/// <param name="NewRecipesFromChefs">Який саме заголовок показати над NewRecipes</param>
public sealed record HomeDto(
    IReadOnlyList<RecipeCardDto>? FromFollowing,
    IReadOnlyList<RecipeCardDto> PopularThisWeek,
    IReadOnlyList<RecipeCardDto> Signature,
    IReadOnlyList<RecipeCardDto> NewRecipes,
    bool NewRecipesFromChefs,
    IReadOnlyList<TopAuthorDto> TopAuthors);

/// <summary>GET /api/home</summary>
public sealed record GetHomeQuery : IRequest<HomeDto>;

internal sealed class GetHomeQueryHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader, TimeProvider timeProvider)
    : IRequestHandler<GetHomeQuery, HomeDto>
{
    private const int BlockSize = 4; // один ряд карток на десктопі
    private const int AuthorsCount = 6;

    public async Task<HomeDto> Handle(GetHomeQuery request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var me = currentUser.UserId;

        // 1) Кожен блок — лише id. DbContext не підтримує паралельних запитів, тож послідовно
        List<Guid>? following = me is { } userId
            ? await FollowingFeed.Recipes(db, userId).Take(BlockSize).Select(r => r.Id).ToListAsync(cancellationToken)
            : null;
        var popular = await Popularity.RecipeIds(db, now).Take(BlockSize).ToListAsync(cancellationToken);

        var newest = PublicRecipes.Query(db).OrderByDescending(r => r.PublishedAt).ThenBy(r => r.Id);
        var signature = await newest.Where(r => r.IsSignature).Take(BlockSize).Select(r => r.Id).ToListAsync(cancellationToken);
        var fresh = await newest
            .Where(r => db.UserRoles.Any(ur => ur.UserId == r.AuthorId && ur.Role == Role.Chef))
            .Take(BlockSize).Select(r => r.Id).ToListAsync(cancellationToken);
        var fromChefs = fresh.Count > 0;
        if (!fromChefs)
        {
            fresh = await newest.Take(BlockSize).Select(r => r.Id).ToListAsync(cancellationToken);
        }

        // 2) Картки всіх блоків — одним завантаженням: той самий рецепт може бути в кількох блоках
        var allIds = popular.Concat(signature).Concat(fresh).Concat(following ?? []).Distinct().ToList();
        var cards = (await loader.LoadAsync(allIds, cancellationToken)).ToDictionary(c => c.Id);
        IReadOnlyList<RecipeCardDto> Cards(List<Guid> ids) => ids.Where(cards.ContainsKey).Select(id => cards[id]).ToList();

        return new HomeDto(
            following is null ? null : Cards(following),
            Cards(popular),
            Cards(signature),
            Cards(fresh),
            fromChefs,
            await LoadTopAuthorsAsync(now, me, cancellationToken));
    }

    private async Task<IReadOnlyList<TopAuthorDto>> LoadTopAuthorsAsync(DateTimeOffset now, Guid? me, CancellationToken cancellationToken)
    {
        var top = await TopAuthors.GetAsync(db, now, AuthorsCount, cancellationToken);
        var ids = top.Select(a => a.AuthorId).ToList();
        var authors = await loader.LoadAuthorsAsync(ids, cancellationToken);
        var followed = me is { } userId
            ? (await db.Follows.Where(f => f.FollowerId == userId && ids.Contains(f.FolloweeId)).Select(f => f.FolloweeId)
                .ToListAsync(cancellationToken)).ToHashSet()
            : [];

        return top.Where(a => authors.ContainsKey(a.AuthorId))
            .Select(a => new TopAuthorDto(authors[a.AuthorId], a.Likes, a.Reviews, followed.Contains(a.AuthorId)))
            .ToList();
    }
}
