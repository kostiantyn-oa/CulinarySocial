using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Menus;

// ---------- Каталог ----------

/// <summary>GET /api/menus — опубліковані сети, новіші першими.</summary>
/// <param name="Tag">Slug тега події</param>
/// <param name="Author">@username — вкладка «Сети меню» в профілі</param>
/// <param name="RecipeId">Сети з цим рецептом — блок «Входить у сети меню»</param>
public sealed record GetMenusQuery(string? Tag, string? Author, Guid? RecipeId, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<MenuSetCardDto>>;

public sealed class GetMenusQueryValidator : AbstractValidator<GetMenusQuery>
{
    public GetMenusQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetMenusQueryHandler(IApplicationDbContext db, MenuReader reader)
    : IRequestHandler<GetMenusQuery, PagedResult<MenuSetCardDto>>
{
    public async Task<PagedResult<MenuSetCardDto>> Handle(GetMenusQuery request, CancellationToken cancellationToken)
    {
        var menus = PublicMenus.Query(db).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Tag))
        {
            menus = menus.Where(m => m.Tags.Any(t => db.Tags.Any(x => x.Id == t.TagId && x.Slug == request.Tag)));
        }
        if (!string.IsNullOrWhiteSpace(request.Author))
        {
            var userName = User.NormalizeUserName(request.Author);
            menus = menus.Where(m => db.Users.Any(u => u.Id == m.AuthorId && u.UserName == userName));
        }
        if (request.RecipeId is { } recipeId)
        {
            menus = menus.Where(m => m.Sections.Any(s => s.Items.Any(i => i.RecipeId == recipeId)));
        }

        var total = await menus.CountAsync(cancellationToken);
        var ids = await menus.OrderByDescending(m => m.PublishedAt).ThenBy(m => m.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);
        return new PagedResult<MenuSetCardDto>(await reader.LoadCardsAsync(ids, cancellationToken), request.Page, request.PageSize, total);
    }
}

/// <summary>GET /api/menus/tags — теги, за якими є сети, з кількістю.</summary>
public sealed record GetMenuTagsQuery : IRequest<IReadOnlyList<TagCountDto>>;

internal sealed class GetMenuTagsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetMenuTagsQuery, IReadOnlyList<TagCountDto>>
{
    public async Task<IReadOnlyList<TagCountDto>> Handle(GetMenuTagsQuery request, CancellationToken cancellationToken)
    {
        var rows = await PublicMenus.Query(db)
            .SelectMany(m => m.Tags)
            .Join(db.Tags, mt => mt.TagId, t => t.Id, (mt, t) => new { t.Slug, t.Name, t.SortOrder })
            .GroupBy(x => new { x.Slug, x.Name, x.SortOrder })
            .Select(g => new { g.Key.Slug, g.Key.Name, g.Key.SortOrder, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(x => x.Count).ThenBy(x => x.SortOrder).Select(x => new TagCountDto(x.Slug, x.Name, x.Count)).ToList();
    }
}

// ---------- Сторінка сету ----------

/// <summary>GET /api/menus/{slug}</summary>
public sealed record GetMenuQuery(string Slug) : IRequest<MenuSetDto>;

internal sealed class GetMenuQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetMenuQuery, MenuSetDto>
{
    public async Task<MenuSetDto> Handle(GetMenuQuery request, CancellationToken cancellationToken)
    {
        var menu = await reader.WithContent().AsNoTracking()
            .FirstOrDefaultAsync(m => m.Slug == request.Slug
                && db.Users.Any(u => u.Id == m.AuthorId && u.Status != UserStatus.Deactivated), cancellationToken);
        if (menu is null || !ContentAccess.CanView(menu.Status, menu.AuthorId, currentUser))
        {
            throw new NotFoundException("Сет меню не знайдено.");
        }

        var recipes = await reader.LoadVisibleRecipesAsync(menu.RecipeIds, cancellationToken);
        var dishes = menu.RecipeIds.Where(recipes.ContainsKey).Select(id => recipes[id]).ToList();
        var sections = menu.Sections.OrderBy(s => s.Order)
            .Select(s =>
            {
                var cards = s.Items.OrderBy(i => i.Order).Where(i => recipes.ContainsKey(i.RecipeId)).Select(i => recipes[i.RecipeId]).ToList();
                return new MenuSectionDto(s.Id, s.Title, CookingTime.Sum(cards.Select(c => c.TotalMinutes)), cards);
            })
            .ToList();

        var author = (await loader.LoadAuthorsAsync([menu.AuthorId], cancellationToken))[menu.AuthorId];
        var covers = await loader.LoadMediaAsync(menu.CoverId is { } coverId ? [coverId] : [], cancellationToken);
        var tags = await loader.LoadTagsAsync(menu.Tags.Select(t => t.TagId), cancellationToken);
        var me = currentUser.UserId;

        return new MenuSetDto(
            menu.Id, menu.Slug, menu.Title, menu.Description, MenuReader.Cover(menu, covers, dishes), author,
            tags.Select(t => t.Tag).ToList(), menu.Layout, sections, CookingTime.Sum(dishes.Select(d => d.TotalMinutes)),
            menu.RecipeIds.Count() - dishes.Count,
            menu.LikesCount, menu.SavesCount, menu.Status, menu.PublishedAt, menu.UpdatedAt,
            me == menu.AuthorId,
            me is not null && await db.MenuSetLikes.AnyAsync(l => l.UserId == me && l.MenuSetId == menu.Id, cancellationToken),
            me is not null && await db.SavedMenuSets.AnyAsync(s => s.UserId == me && s.MenuSetId == menu.Id, cancellationToken),
            me is not null && await db.Follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == menu.AuthorId, cancellationToken));
    }
}

// ---------- Масштабування ----------

/// <summary>
/// GET /api/menus/{id}/scale?guests= — інгредієнти всіх страв на N гостей: кожна страва — по порції на гостя.
/// Рахує той самий QuantityScaler, що й сторінка рецепта.
/// </summary>
public sealed record ScaleMenuQuery(Guid Id, int Guests) : IRequest<MenuScaleDto>;

public sealed class ScaleMenuQueryValidator : AbstractValidator<ScaleMenuQuery>
{
    public ScaleMenuQueryValidator()
        => RuleFor(x => x.Guests).InclusiveBetween(MenuConstraints.MinGuests, MenuConstraints.MaxGuests);
}

internal sealed class ScaleMenuQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuReader reader)
    : IRequestHandler<ScaleMenuQuery, MenuScaleDto>
{
    public async Task<MenuScaleDto> Handle(ScaleMenuQuery request, CancellationToken cancellationToken)
    {
        var menu = await reader.WithContent().AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken);
        if (menu is null || !ContentAccess.CanView(menu.Status, menu.AuthorId, currentUser))
        {
            throw new NotFoundException("Сет меню не знайдено.");
        }

        var ids = menu.RecipeIds.Distinct().ToList();
        var recipes = await PublicRecipes.Query(db).AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancellationToken);
        var units = await db.Units.AsNoTracking().ToListAsync(cancellationToken);
        var unitsById = units.ToDictionary(u => u.Id);
        var ingredientIds = recipes.SelectMany(r => r.IngredientGroups).SelectMany(g => g.Ingredients).Select(i => i.IngredientId).Distinct().ToList();
        var names = await db.Ingredients.AsNoTracking().Where(i => ingredientIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Name })
            .ToDictionaryAsync(i => i.Id, i => i.Name, cancellationToken);

        return new MenuScaleDto(request.Guests, recipes.OrderBy(r => ids.IndexOf(r.Id)).Select(r =>
        {
            var factor = QuantityScaler.Factor(r.Servings, request.Guests);
            return new MenuRecipeScaleDto(r.Id, r.Servings, r.IngredientGroups.OrderBy(g => g.Order)
                .SelectMany(g => g.Ingredients.OrderBy(i => i.Order))
                .Select(i =>
                {
                    var scaled = QuantityScaler.Scale(i.Amount, i.UnitId is { } unitId ? unitsById.GetValueOrDefault(unitId) : null, factor, units);
                    var unit = scaled.UnitId is { } id ? unitsById.GetValueOrDefault(id) : null;
                    return new MenuIngredientDto(
                        names.GetValueOrDefault(i.IngredientId, string.Empty), i.Note, i.IsOptional, scaled.Amount.Trim(),
                        unit is null ? null : new UnitRefDto(unit.Id, unit.Name, unit.Abbreviation), scaled.ExactAmount.Trim());
                })
                .ToList());
        }).ToList());
    }
}

// ---------- Конструктор ----------

/// <summary>GET /api/menus/{id}/edit — лише автор.</summary>
public sealed record GetMenuForEditQuery(Guid Id) : IRequest<MenuSetEditorDto>;

internal sealed class GetMenuForEditQueryHandler(ICurrentUser currentUser, MenuReader reader)
    : IRequestHandler<GetMenuForEditQuery, MenuSetEditorDto>
{
    public async Task<MenuSetEditorDto> Handle(GetMenuForEditQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        return await reader.ToEditorDtoAsync(await reader.LoadOwnedAsync(request.Id, me, cancellationToken), cancellationToken);
    }
}

// ---------- Збережені ----------

/// <summary>GET /api/me/saved-menus — останні збережені першими; приховані й видалені не показуються.</summary>
public sealed record GetSavedMenusQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<MenuSetCardDto>>;

public sealed class GetSavedMenusQueryValidator : AbstractValidator<GetSavedMenusQuery>
{
    public GetSavedMenusQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetSavedMenusQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuReader reader)
    : IRequestHandler<GetSavedMenusQuery, PagedResult<MenuSetCardDto>>
{
    public async Task<PagedResult<MenuSetCardDto>> Handle(GetSavedMenusQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var saved = db.SavedMenuSets.AsNoTracking().Where(s => s.UserId == me)
            .Join(PublicMenus.Query(db), s => s.MenuSetId, m => m.Id, (s, m) => new { m.Id, s.SavedAt });
        var total = await saved.CountAsync(cancellationToken);
        var ids = await saved.OrderByDescending(x => x.SavedAt).ThenBy(x => x.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        return new PagedResult<MenuSetCardDto>(await reader.LoadCardsAsync(ids, cancellationToken), request.Page, request.PageSize, total);
    }
}

// ---------- Студія ----------

/// <summary>GET /api/studio/menus?status= — власні сети, останні змінені першими.</summary>
public sealed record GetStudioMenusQuery(ContentStatus? Status, int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<StudioMenusDto>;

public sealed class GetStudioMenusQueryValidator : AbstractValidator<GetStudioMenusQuery>
{
    public GetStudioMenusQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetStudioMenusQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuReader reader)
    : IRequestHandler<GetStudioMenusQuery, StudioMenusDto>
{
    public async Task<StudioMenusDto> Handle(GetStudioMenusQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var mine = db.MenuSets.AsNoTracking().Where(m => m.AuthorId == me);
        var counts = await mine.GroupBy(m => m.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var filtered = request.Status is { } status ? mine.Where(m => m.Status == status) : mine;
        var total = request.Status is { } s ? counts.GetValueOrDefault(s) : counts.Values.Sum();
        var ids = await filtered.OrderByDescending(m => m.UpdatedAt).ThenBy(m => m.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        return new StudioMenusDto(
            new PagedResult<MenuSetCardDto>(await reader.LoadCardsAsync(ids, cancellationToken), request.Page, request.PageSize, total),
            StudioContentCountsDto.From(counts));
    }
}
