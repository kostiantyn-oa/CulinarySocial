using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Menus;

/// <summary>Видимі всім сети: опубліковані, автор активний. Лайки, збереження й коментарі — лише для них.</summary>
internal static class PublicMenus
{
    public static IQueryable<MenuSet> Query(IApplicationDbContext db)
        => db.MenuSets.Where(m => m.Status == ContentStatus.Published
            && db.Users.Any(u => u.Id == m.AuthorId && u.Status != UserStatus.Deactivated));

    public static async Task<(Guid Id, Guid AuthorId)> GetAsync(IApplicationDbContext db, Guid menuId, CancellationToken cancellationToken)
    {
        var menu = await Query(db).AsNoTracking()
            .Where(m => m.Id == menuId)
            .Select(m => new { m.Id, m.AuthorId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Сет меню не знайдено.");
        return (menu.Id, menu.AuthorId);
    }
}

/// <summary>Сети меню → DTO: картки за списком id (порядок зберігається) і форма конструктора.</summary>
internal sealed class MenuReader(IApplicationDbContext db, RecipeCardLoader loader)
{
    public IQueryable<MenuSet> WithContent()
        => db.MenuSets.Include(m => m.Tags).Include(m => m.Sections).ThenInclude(s => s.Items);

    /// <summary>Картки рецептів, які досі опубліковані.</summary>
    public async Task<Dictionary<Guid, RecipeCardDto>> LoadVisibleRecipesAsync(IEnumerable<Guid> recipeIds, CancellationToken cancellationToken)
    {
        var ids = recipeIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        var visible = await PublicRecipes.Query(db).Where(r => ids.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken);
        return (await loader.LoadAsync(visible, cancellationToken)).ToDictionary(r => r.Id);
    }

    public async Task<IReadOnlyList<MenuSetCardDto>> LoadCardsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var idList = ids.Distinct().ToList();
        var menus = await WithContent().AsNoTracking().Where(m => idList.Contains(m.Id)).ToListAsync(cancellationToken);
        var recipes = await LoadVisibleRecipesAsync(menus.SelectMany(m => m.RecipeIds), cancellationToken);
        var authors = await loader.LoadAuthorsAsync(menus.Select(m => m.AuthorId).Distinct().ToList(), cancellationToken);
        var covers = await loader.LoadMediaAsync(menus.Select(m => m.CoverId).OfType<Guid>().ToList(), cancellationToken);
        var tags = await loader.LoadTagsAsync(menus.SelectMany(m => m.Tags).Select(t => t.TagId), cancellationToken);
        var byId = menus.ToDictionary(m => m.Id);

        return ids.Where(byId.ContainsKey).Select(id => byId[id])
            .Select(m =>
            {
                var dishes = m.RecipeIds.Where(recipes.ContainsKey).Select(id => recipes[id]).ToList();
                return new MenuSetCardDto(
                    m.Id, m.Slug, m.Title, m.Description,
                    Cover(m, covers, dishes),
                    authors[m.AuthorId],
                    tags.Where(t => m.Tags.Any(x => x.TagId == t.Id)).Select(t => t.Tag).ToList(),
                    m.Layout, m.Sections.Count, dishes.Count, CookingTime.Sum(dishes.Select(d => d.TotalMinutes)),
                    m.LikesCount, m.SavesCount, m.Status, m.PublishedAt, m.UpdatedAt);
            })
            .ToList();
    }

    public static MediaRefDto? Cover(MenuSet menu, IReadOnlyDictionary<Guid, MediaRefDto> covers, IEnumerable<RecipeCardDto> dishes)
        => (menu.CoverId is { } coverId ? covers.GetValueOrDefault(coverId) : null)
            ?? dishes.Select(d => d.Cover).FirstOrDefault(c => c is not null);

    public async Task<MenuSet> LoadOwnedAsync(Guid menuId, Guid userId, CancellationToken cancellationToken)
    {
        var menu = await WithContent().FirstOrDefaultAsync(m => m.Id == menuId, cancellationToken)
            ?? throw new NotFoundException("Сет меню не знайдено.");
        return menu.IsOwnedBy(userId) ? menu : throw new ForbiddenAccessException("Редагувати сет меню може лише його автор.");
    }

    public async Task<MenuSetEditorDto> ToEditorDtoAsync(MenuSet menu, CancellationToken cancellationToken)
    {
        var visible = await LoadVisibleRecipesAsync(menu.RecipeIds, cancellationToken);
        var cover = menu.CoverId is { } coverId
            ? (await loader.LoadMediaAsync([coverId], cancellationToken)).GetValueOrDefault(coverId)
            : null;
        var sections = menu.Sections.OrderBy(s => s.Order)
            .Select(s => new MenuEditorSectionDto(s.Title, s.Items.OrderBy(i => i.Order)
                .Select(i => new MenuEditorItemDto(i.RecipeId, visible.GetValueOrDefault(i.RecipeId), visible.ContainsKey(i.RecipeId)))
                .ToList()))
            .ToList();
        return new MenuSetEditorDto(
            menu.Id, menu.Slug, menu.Status, menu.Title, menu.Description, cover, menu.Layout, sections,
            menu.Tags.Select(t => t.TagId).ToList(), menu.PublishedAt, menu.UpdatedAt, menu.GetPublishProblems());
    }
}
