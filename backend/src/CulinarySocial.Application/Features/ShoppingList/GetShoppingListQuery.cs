using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Shopping;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.ShoppingList;

/// <param name="Amount">Уже округлена для покупки; null — «за смаком» або власний пункт</param>
public sealed record ShoppingListItemDto(Guid Id, string Name, decimal? Amount, UnitRefDto? Unit, bool IsChecked, bool IsCustom);

/// <param name="Category">Категорія інгредієнта; null — власні пункти й інгредієнти без категорії</param>
public sealed record ShoppingListGroupDto(string? Category, IReadOnlyList<ShoppingListItemDto> Items);

public sealed record ShoppingListSourceDto(Guid RecipeId, string Slug, string Title, int Servings);

public sealed record ShoppingListDto(IReadOnlyList<ShoppingListGroupDto> Groups, IReadOnlyList<ShoppingListSourceDto> Sources);

/// <summary>GET /api/me/shopping-list — згруповано за категоріями в порядку довідника (овочі, молочне, бакалія…).</summary>
public sealed record GetShoppingListQuery : IRequest<ShoppingListDto>;

internal sealed class GetShoppingListQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetShoppingListQuery, ShoppingListDto>
{
    public async Task<ShoppingListDto> Handle(GetShoppingListQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var items = await db.ShoppingListItems.AsNoTracking().Where(i => i.UserId == me).ToListAsync(cancellationToken);

        var ingredientIds = items.Where(i => i.IngredientId.HasValue).Select(i => i.IngredientId!.Value).Distinct().ToList();
        var ingredients = await db.Ingredients.AsNoTracking()
            .Where(i => ingredientIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Name, i.CategoryId })
            .ToDictionaryAsync(i => i.Id, cancellationToken);
        var categories = await db.IngredientCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, cancellationToken);
        var units = await db.Units.AsNoTracking().ToListAsync(cancellationToken);
        var unitsById = units.ToDictionary(u => u.Id);

        var groups = items
            .Select(item =>
            {
                var ingredient = item.IngredientId is { } id ? ingredients.GetValueOrDefault(id) : null;
                var category = ingredient?.CategoryId is { } categoryId ? categories.GetValueOrDefault(categoryId) : null;
                var shown = ShoppingListMerger.Display(
                    item.Amount, item.UnitId is { } unitId ? unitsById.GetValueOrDefault(unitId) : null, units);
                var unit = shown.UnitId is { } shownId ? unitsById.GetValueOrDefault(shownId) : null;
                return new
                {
                    Category = category,
                    Dto = new ShoppingListItemDto(
                        item.Id,
                        item.CustomText ?? ingredient?.Name ?? string.Empty,
                        shown.Amount.Trim(),
                        shown.Amount is null || unit is null ? null : new UnitRefDto(unit.Id, unit.Name, unit.Abbreviation),
                        item.IsChecked,
                        item.CustomText is not null),
                };
            })
            .GroupBy(x => x.Category?.Id)
            .OrderBy(g => g.First().Category?.SortOrder ?? int.MaxValue) // без категорії — в кінці
            .Select(g => new ShoppingListGroupDto(
                g.First().Category?.Name,
                // порядок не залежить від галочки: рядок не «стрибає», коли його позначають
                g.Select(x => x.Dto).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(i => i.Id).ToList()))
            .ToList();

        var visibleRecipes = PublicRecipes.Query(db);
        var sources = await db.ShoppingListSources.AsNoTracking()
            .Where(s => s.UserId == me)
            .Join(visibleRecipes, s => s.RecipeId, r => r.Id, (s, r) => new { r.Id, r.Slug, r.Title, s.Servings })
            .OrderBy(x => x.Title)
            .ToListAsync(cancellationToken);

        return new ShoppingListDto(groups, sources.Select(s => new ShoppingListSourceDto(s.Id, s.Slug, s.Title, s.Servings)).ToList());
    }
}
