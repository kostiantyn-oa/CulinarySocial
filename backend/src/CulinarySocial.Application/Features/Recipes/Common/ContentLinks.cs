using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Menus;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

public enum ContentKind
{
    Recipe,
    Post,
    MenuSet,
}

/// <summary>Посилання на рецепт, пост або сет — для сповіщень і модерації.</summary>
/// <param name="IsAvailable">false — видалено або приховано: назву показуємо, а посилання — ні</param>
public sealed record ContentLinkDto(ContentKind Kind, Guid Id, string Slug, string Title, bool IsAvailable);

internal sealed class ContentLinkReader(IApplicationDbContext db)
{
    /// <summary>IgnoreQueryFilters: назва потрібна й для видаленого контенту, а чи можна його відкрити — перевіряємо окремо.</summary>
    public async Task<Dictionary<Guid, ContentLinkDto>> LoadAsync(
        IEnumerable<Guid?> recipes, IEnumerable<Guid?> posts, IEnumerable<Guid?> menus, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, ContentLinkDto>();

        if (Distinct(recipes) is { Count: > 0 } recipeIds)
        {
            var visible = await PublicRecipes.Query(db).Where(r => recipeIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken);
            var rows = await db.Recipes.IgnoreQueryFilters().Where(r => recipeIds.Contains(r.Id))
                .Select(r => new { r.Id, r.Slug, r.Title }).ToListAsync(cancellationToken);
            rows.ForEach(r => result[r.Id] = new(ContentKind.Recipe, r.Id, r.Slug, r.Title, visible.Contains(r.Id)));
        }
        if (Distinct(posts) is { Count: > 0 } postIds)
        {
            var visible = await PublicPosts.Query(db).Where(p => postIds.Contains(p.Id)).Select(p => p.Id).ToListAsync(cancellationToken);
            var rows = await db.BlogPosts.IgnoreQueryFilters().Where(p => postIds.Contains(p.Id))
                .Select(p => new { p.Id, p.Slug, p.Title }).ToListAsync(cancellationToken);
            rows.ForEach(p => result[p.Id] = new(ContentKind.Post, p.Id, p.Slug, p.Title, visible.Contains(p.Id)));
        }
        if (Distinct(menus) is { Count: > 0 } menuIds)
        {
            var visible = await PublicMenus.Query(db).Where(m => menuIds.Contains(m.Id)).Select(m => m.Id).ToListAsync(cancellationToken);
            var rows = await db.MenuSets.IgnoreQueryFilters().Where(m => menuIds.Contains(m.Id))
                .Select(m => new { m.Id, m.Slug, m.Title }).ToListAsync(cancellationToken);
            rows.ForEach(m => result[m.Id] = new(ContentKind.MenuSet, m.Id, m.Slug, m.Title, visible.Contains(m.Id)));
        }

        return result;
    }

    private static List<Guid> Distinct(IEnumerable<Guid?> ids) => ids.OfType<Guid>().Distinct().ToList();
}
