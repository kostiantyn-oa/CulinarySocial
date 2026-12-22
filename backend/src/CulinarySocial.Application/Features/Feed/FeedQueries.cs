using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Feed;

/// <summary>Вид запису стрічки. Блог-пости й сети меню додадуться на етапі 8.</summary>
public enum FeedItemType
{
    Recipe,
}

/// <summary>Запис стрічки підписок: вид + дані саме цього виду (на етапі 8 поруч стануть Post і MenuSet).</summary>
public sealed record FeedItemDto(FeedItemType Type, DateTimeOffset PublishedAt, RecipeCardDto? Recipe);

// ---------- «Підписки» ----------

/// <summary>GET /api/feed/following — нове від тих, на кого я підписаний, новіші першими.</summary>
public sealed record GetFollowingFeedQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<FeedItemDto>>;

public sealed class GetFollowingFeedQueryValidator : AbstractValidator<GetFollowingFeedQuery>
{
    public GetFollowingFeedQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal static class FollowingFeed
{
    public static IOrderedQueryable<Recipe> Recipes(IApplicationDbContext db, Guid userId)
        => PublicRecipes.Query(db)
            .Where(r => db.Follows.Any(f => f.FollowerId == userId && f.FolloweeId == r.AuthorId))
            .OrderByDescending(r => r.PublishedAt)
            .ThenBy(r => r.Id);
}

internal sealed class GetFollowingFeedQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetFollowingFeedQuery, PagedResult<FeedItemDto>>
{
    public async Task<PagedResult<FeedItemDto>> Handle(GetFollowingFeedQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipes = FollowingFeed.Recipes(db, me);

        var total = await recipes.CountAsync(cancellationToken);
        var ids = await recipes
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var cards = await loader.LoadAsync(ids, cancellationToken);
        var items = cards.Select(c => new FeedItemDto(FeedItemType.Recipe, c.PublishedAt ?? c.UpdatedAt, c)).ToList();
        return new PagedResult<FeedItemDto>(items, request.Page, request.PageSize, total);
    }
}

// ---------- «Популярне» ----------

/// <summary>GET /api/feed/popular — для всіх, зокрема гостей.</summary>
public sealed record GetPopularFeedQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<RecipeCardDto>>;

public sealed class GetPopularFeedQueryValidator : AbstractValidator<GetPopularFeedQuery>
{
    public GetPopularFeedQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetPopularFeedQueryHandler(IApplicationDbContext db, RecipeCardLoader loader, TimeProvider timeProvider)
    : IRequestHandler<GetPopularFeedQuery, PagedResult<RecipeCardDto>>
{
    public async Task<PagedResult<RecipeCardDto>> Handle(GetPopularFeedQuery request, CancellationToken cancellationToken)
    {
        var popular = Popularity.RecipeIds(db, timeProvider.GetUtcNow());

        var total = await popular.CountAsync(cancellationToken);
        var ids = await popular
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RecipeCardDto>(await loader.LoadAsync(ids, cancellationToken), request.Page, request.PageSize, total);
    }
}
