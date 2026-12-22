using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Collections;

// ---------- Мої колекції ----------

/// <summary>GET /api/me/collections?recipeId= — «Збережене» першим, далі новіші. recipeId — для галочок у меню «Зберегти».</summary>
public sealed record GetMyCollectionsQuery(Guid? RecipeId = null) : IRequest<IReadOnlyList<CollectionSummaryDto>>;

internal sealed class GetMyCollectionsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader)
    : IRequestHandler<GetMyCollectionsQuery, IReadOnlyList<CollectionSummaryDto>>
{
    public async Task<IReadOnlyList<CollectionSummaryDto>> Handle(GetMyCollectionsQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        await reader.EnsureDefaultAsync(me, cancellationToken);

        var collections = await db.Collections.AsNoTracking()
            .Where(c => c.UserId == me)
            .OrderByDescending(c => c.IsDefault)
            .ThenByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
        return await reader.BuildAsync(collections, request.RecipeId, cancellationToken);
    }
}

// ---------- Публічні колекції профілю ----------

/// <summary>GET /api/users/{username}/collections — вкладка «Колекції» в профілі.</summary>
public sealed record GetUserCollectionsQuery(string UserName) : IRequest<IReadOnlyList<CollectionSummaryDto>>;

internal sealed class GetUserCollectionsQueryHandler(IApplicationDbContext db, CollectionReader reader)
    : IRequestHandler<GetUserCollectionsQuery, IReadOnlyList<CollectionSummaryDto>>
{
    public async Task<IReadOnlyList<CollectionSummaryDto>> Handle(GetUserCollectionsQuery request, CancellationToken cancellationToken)
    {
        var userName = User.NormalizeUserName(request.UserName);
        var userId = await db.Users
            .Where(u => u.UserName == userName && u.Status != UserStatus.Deactivated)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Користувача не знайдено.");

        var collections = await db.Collections.AsNoTracking()
            .Where(c => c.UserId == userId && c.IsPublic)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
        return await reader.BuildAsync(collections, null, cancellationToken);
    }
}

// ---------- Сторінка колекції ----------

/// <summary>GET /api/collections/{id} — публічна для всіх; приватна — лише власник, іншим 404.</summary>
public sealed record GetCollectionQuery(Guid Id, int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<CollectionDetailDto>;

public sealed class GetCollectionQueryValidator : AbstractValidator<GetCollectionQuery>
{
    public GetCollectionQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetCollectionQueryHandler(
    IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetCollectionQuery, CollectionDetailDto>
{
    public async Task<CollectionDetailDto> Handle(GetCollectionQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId;
        var collection = await db.Collections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id && (c.IsPublic || c.UserId == me), cancellationToken)
            ?? throw new NotFoundException("Колекцію не знайдено.");

        // Власник видалив акаунт — його публічні колекції теж зникають
        var owners = await loader.LoadActiveAuthorsAsync([collection.UserId], cancellationToken);
        if (!owners.TryGetValue(collection.UserId, out var owner))
        {
            throw new NotFoundException("Колекцію не знайдено.");
        }

        var visibleRecipes = PublicRecipes.Query(db);
        var recipes = db.CollectionRecipes.AsNoTracking()
            .Where(x => x.CollectionId == collection.Id)
            .Join(visibleRecipes, x => x.RecipeId, r => r.Id, (x, r) => new { r.Id, x.AddedAt });

        var total = await recipes.CountAsync(cancellationToken);
        var ids = await recipes
            .OrderByDescending(x => x.AddedAt)
            .ThenBy(x => x.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var summary = await reader.BuildAsync(collection, cancellationToken);
        return new CollectionDetailDto(
            collection.Id,
            collection.Name,
            collection.Description,
            summary.Cover,
            collection.CoverId is null ? null : summary.Cover,
            collection.IsPublic,
            collection.IsDefault,
            owner,
            me == collection.UserId,
            new PagedResult<RecipeCardDto>(await loader.LoadAsync(ids, cancellationToken), request.Page, request.PageSize, total));
    }
}
