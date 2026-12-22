using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Reviews;

// ---------- Відгуки рецепта ----------

/// <summary>
/// GET /api/recipes/{id}/reviews — підсумок (середня, розподіл), власний відгук і сторінка списку.
/// Фільтри: за кількістю зірок (клік по рядку розподілу) і «лише з фото».
/// Порядок: «Вибір автора» першим, далі новіші.
/// </summary>
public sealed record GetRecipeReviewsQuery(
    Guid RecipeId, int? Rating = null, bool WithPhotos = false, int Page = 1, int PageSize = 10) : IRequest<RecipeReviewsDto>;

public sealed class GetRecipeReviewsQueryValidator : AbstractValidator<GetRecipeReviewsQuery>
{
    public GetRecipeReviewsQueryValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(ReviewConstraints.MinRating, ReviewConstraints.MaxRating);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetRecipeReviewsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, ReviewReader reader)
    : IRequestHandler<GetRecipeReviewsQuery, RecipeReviewsDto>
{
    public async Task<RecipeReviewsDto> Handle(GetRecipeReviewsQuery request, CancellationToken cancellationToken)
    {
        var (recipeId, authorId) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);
        var all = db.Reviews.AsNoTracking().Where(r => r.RecipeId == recipeId);

        // Підсумок одним GROUP BY; середню рахуємо з нього ж — збігається з денормалізованою
        var buckets = await all.GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var count = buckets.Sum(b => b.Count);
        var average = count == 0 ? 0m : Math.Round((decimal)buckets.Sum(b => b.Rating * b.Count) / count, 2, MidpointRounding.AwayFromZero);
        var distribution = Enumerable.Range(ReviewConstraints.MinRating, ReviewConstraints.MaxRating)
            .Reverse()
            .Select(rating => new RatingBucketDto(rating, buckets.FirstOrDefault(b => b.Rating == rating)?.Count ?? 0))
            .ToList();
        var photosCount = await all.SelectMany(r => r.Photos).CountAsync(cancellationToken);

        var filtered = all;
        if (request.Rating is { } stars)
        {
            filtered = filtered.Where(r => r.Rating == stars);
        }
        if (request.WithPhotos)
        {
            filtered = filtered.Where(r => r.Photos.Any());
        }

        var total = await filtered.CountAsync(cancellationToken);
        var page = await filtered
            .Include(r => r.Photos)
            .OrderByDescending(r => r.IsAuthorsChoice)
            .ThenByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var me = currentUser.UserId;
        var mine = me is { } userId
            ? await all.Include(r => r.Photos).FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken)
            : null;

        var items = await reader.BuildAsync(page, cancellationToken);
        var myReview = mine is null ? null : (await reader.BuildAsync([mine], cancellationToken))[0];

        return new RecipeReviewsDto(
            new ReviewSummaryDto(average, count, distribution, photosCount),
            myReview,
            CanReview: me is not null && me != authorId && mine is null,
            IsRecipeAuthor: me == authorId,
            new PagedResult<ReviewDto>(items, request.Page, request.PageSize, total));
    }
}

// ---------- Галерея «Як це вийшло в інших» ----------

/// <summary>GET /api/recipes/{id}/reviews/photos — фото з усіх відгуків, новіші першими.</summary>
public sealed record GetReviewPhotosQuery(Guid RecipeId, int Page = 1, int PageSize = 24) : IRequest<PagedResult<ReviewPhotoDto>>;

public sealed class GetReviewPhotosQueryValidator : AbstractValidator<GetReviewPhotosQuery>
{
    public GetReviewPhotosQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetReviewPhotosQueryHandler(IApplicationDbContext db, ReviewReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetReviewPhotosQuery, PagedResult<ReviewPhotoDto>>
{
    public async Task<PagedResult<ReviewPhotoDto>> Handle(GetReviewPhotosQuery request, CancellationToken cancellationToken)
    {
        var (recipeId, _) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);
        var photos = db.Reviews.AsNoTracking()
            .Where(r => r.RecipeId == recipeId)
            .SelectMany(r => r.Photos.Select(p => new { ReviewId = r.Id, r.UserId, r.Rating, r.CreatedAt, p.MediaId, p.Order }));

        var total = await photos.CountAsync(cancellationToken);
        var rows = await photos
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.ReviewId)
            .ThenBy(p => p.Order)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var media = await loader.LoadMediaAsync(rows.Select(r => r.MediaId).ToList(), cancellationToken);
        var authors = await reader.LoadAuthorsAsync(rows.Select(r => r.UserId).Distinct().ToList(), cancellationToken);

        var items = rows.Where(r => media.ContainsKey(r.MediaId))
            .Select(r => new ReviewPhotoDto(r.ReviewId, media[r.MediaId], r.Rating, authors.GetValueOrDefault(r.UserId), r.CreatedAt))
            .ToList();
        return new PagedResult<ReviewPhotoDto>(items, request.Page, request.PageSize, total);
    }
}

// ---------- Вкладка «Відгуки» в профілі ----------

/// <summary>GET /api/users/{username}/reviews — відгуки користувача на видимі рецепти, новіші першими.</summary>
public sealed record GetUserReviewsQuery(string UserName, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<UserReviewDto>>;

public sealed class GetUserReviewsQueryValidator : AbstractValidator<GetUserReviewsQuery>
{
    public GetUserReviewsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetUserReviewsQueryHandler(IApplicationDbContext db, ReviewReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetUserReviewsQuery, PagedResult<UserReviewDto>>
{
    public async Task<PagedResult<UserReviewDto>> Handle(GetUserReviewsQuery request, CancellationToken cancellationToken)
    {
        var userName = User.NormalizeUserName(request.UserName);
        var userId = await db.Users
            .Where(u => u.UserName == userName && u.Status != UserStatus.Deactivated)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Користувача не знайдено.");

        var visibleRecipeIds = PublicRecipes.Query(db).Select(x => x.Id);
        var reviews = db.Reviews.AsNoTracking()
            .Where(r => r.UserId == userId && visibleRecipeIds.Contains(r.RecipeId));

        var total = await reviews.CountAsync(cancellationToken);
        var page = await reviews
            .Include(r => r.Photos)
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var recipeIds = page.Select(r => r.RecipeId).Distinct().ToList();
        var recipes = await db.Recipes.AsNoTracking()
            .Where(r => recipeIds.Contains(r.Id))
            .Select(r => new { r.Id, r.Slug, r.Title, r.CoverId })
            .ToListAsync(cancellationToken);
        var covers = await loader.LoadMediaAsync(recipes.Where(r => r.CoverId.HasValue).Select(r => r.CoverId!.Value).ToList(), cancellationToken);
        var recipeRefs = recipes.ToDictionary(
            r => r.Id,
            r => new RecipeRefDto(r.Id, r.Slug, r.Title, r.CoverId is { } coverId ? covers.GetValueOrDefault(coverId) : null));

        var dtos = await reader.BuildAsync(page, cancellationToken);
        var items = dtos.Where(d => recipeRefs.ContainsKey(d.RecipeId))
            .Select(d => new UserReviewDto(d, recipeRefs[d.RecipeId]))
            .ToList();
        return new PagedResult<UserReviewDto>(items, request.Page, request.PageSize, total);
    }
}
