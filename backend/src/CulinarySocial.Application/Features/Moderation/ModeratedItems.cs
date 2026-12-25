using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Comments;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Reviews;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

/// <summary>Об'єкт скарги, як його бачить модератор: разом із прихованим і видаленим.</summary>
/// <param name="Label">Назва або ім'я; для коментаря й відгуку — початок тексту</param>
/// <param name="Text">Повний текст коментаря, відгуку, біографія чи опис</param>
/// <param name="Link">Сам рецепт, пост, сет або той, під яким залишено коментар чи відгук</param>
public sealed record ModeratedItemDto(
    ModerationTargetType Type, Guid Id, AuthorSummaryDto? Author, string Label, string? Text, IReadOnlyList<MediaRefDto> Photos,
    ContentLinkDto? Link, bool IsHidden, bool IsDeleted);

/// <summary>Те саме для дій: сутність завантажено для зміни.</summary>
internal sealed record ModeratedContent(ModerationTargetType Type, Guid Id, Guid AuthorId, string Label, object Entity, bool IsDeleted)
{
    public IModerated? Moderated => Entity as IModerated;
    public bool IsHidden => Moderated?.IsHidden == true;
}

/// <summary>
/// Шість типів об'єктів за парою TargetType + TargetId — єдине місце, що знає, де який лежить.
/// Усюди IgnoreQueryFilters: модератор має бачити й приховане, і вже видалене автором.
/// </summary>
internal sealed class ModeratedItems(IApplicationDbContext db, RecipeCardLoader loader, ContentLinkReader links)
{
    private const int LabelLength = 100;

    /// <summary>Поскаржитися можна лише на те, що видно всім; інакше 404.</summary>
    public async Task<Guid> GetPublicAuthorAsync(ModerationTargetType type, Guid id, CancellationToken cancellationToken)
    {
        switch (type)
        {
            case ModerationTargetType.Recipe:
                return (await PublicRecipes.GetAsync(db, id, cancellationToken)).AuthorId;
            case ModerationTargetType.Post:
                return (await PublicPosts.GetAsync(db, id, cancellationToken)).AuthorId;
            case ModerationTargetType.MenuSet:
                return (await PublicMenus.GetAsync(db, id, cancellationToken)).AuthorId;
            case ModerationTargetType.Comment:
                return (await CommentRules.LoadAsync(db, id, cancellationToken)).Comment.UserId;
            case ModerationTargetType.Review:
                return (await ReviewRules.LoadAsync(db, id, cancellationToken)).Review.UserId;
            case ModerationTargetType.User when await db.Users.AnyAsync(u => u.Id == id && u.Status != UserStatus.Deactivated, cancellationToken):
                return id;
            default:
                throw new NotFoundException("Об'єкт скарги не знайдено.");
        }
    }

    /// <summary>
    /// Для дії модератора. Склад рецепта й сету завантажуємо лише для повернення на сайт (перевірка, чи можна публікувати):
    /// при видаленні EF каскадом стер би завантажені дочірні рядки, хоча саме видалення м'яке.
    /// </summary>
    public async Task<ModeratedContent> LoadForActionAsync(ModerationTargetType type, Guid id, bool withContent, CancellationToken cancellationToken)
    {
        ModeratedContent? content = type switch
        {
            ModerationTargetType.Recipe => await Recipes(withContent).FirstOrDefaultAsync(r => r.Id == id, cancellationToken) is { } r
                ? new(type, id, r.AuthorId, r.Title, r, r.DeletedAt is not null) : null,
            ModerationTargetType.Post => await db.BlogPosts.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == id, cancellationToken) is { } p
                ? new(type, id, p.AuthorId, p.Title, p, p.DeletedAt is not null) : null,
            ModerationTargetType.MenuSet => await Menus(withContent).FirstOrDefaultAsync(m => m.Id == id, cancellationToken) is { } m
                ? new(type, id, m.AuthorId, m.Title, m, m.DeletedAt is not null) : null,
            ModerationTargetType.Comment => await db.Comments.FirstOrDefaultAsync(c => c.Id == id, cancellationToken) is { } c
                ? new(type, id, c.UserId, Short(c.Text), c, c.IsDeleted) : null,
            ModerationTargetType.Review => await db.Reviews.IgnoreQueryFilters().FirstOrDefaultAsync(v => v.Id == id, cancellationToken) is { } v
                ? new(type, id, v.UserId, Short(v.Text), v, v.DeletedAt is not null) : null,
            ModerationTargetType.User => await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == id, cancellationToken) is { } u
                ? new(type, id, u.Id, u.DisplayName, u, u.IsDeactivated) : null,
            _ => null,
        };
        return content ?? throw new NotFoundException("Об'єкт не знайдено.");
    }

    /// <summary>Картки для черги й журналу: по одному-два запити на тип, а не на кожен рядок.</summary>
    public async Task<Dictionary<(ModerationTargetType Type, Guid Id), ModeratedItemDto>> LoadAsync(
        IEnumerable<(ModerationTargetType Type, Guid Id)> keys, CancellationToken cancellationToken)
    {
        var ids = keys.Distinct().ToLookup(k => k.Type, k => k.Id);
        List<Guid> Of(ModerationTargetType type) => ids[type].ToList();
        var rows = new List<Row>();

        if (Of(ModerationTargetType.Recipe) is { Count: > 0 } recipeIds)
        {
            rows.AddRange((await db.Recipes.IgnoreQueryFilters().AsNoTracking().Where(r => recipeIds.Contains(r.Id))
                    .Select(r => new { r.Id, r.AuthorId, r.Title, r.Description, r.Status, r.DeletedAt }).ToListAsync(cancellationToken))
                .Select(r => new Row(ModerationTargetType.Recipe, r.Id, r.AuthorId, r.Title, r.Description, r.Status == RecipeStatus.Hidden, r.DeletedAt is not null, RecipeId: r.Id)));
        }
        if (Of(ModerationTargetType.Post) is { Count: > 0 } postIds)
        {
            rows.AddRange((await db.BlogPosts.IgnoreQueryFilters().AsNoTracking().Where(p => postIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.AuthorId, p.Title, p.Excerpt, p.Status, p.DeletedAt }).ToListAsync(cancellationToken))
                .Select(p => new Row(ModerationTargetType.Post, p.Id, p.AuthorId, p.Title, p.Excerpt, p.Status == ContentStatus.Hidden, p.DeletedAt is not null, PostId: p.Id)));
        }
        if (Of(ModerationTargetType.MenuSet) is { Count: > 0 } menuIds)
        {
            rows.AddRange((await db.MenuSets.IgnoreQueryFilters().AsNoTracking().Where(m => menuIds.Contains(m.Id))
                    .Select(m => new { m.Id, m.AuthorId, m.Title, m.Description, m.Status, m.DeletedAt }).ToListAsync(cancellationToken))
                .Select(m => new Row(ModerationTargetType.MenuSet, m.Id, m.AuthorId, m.Title, m.Description, m.Status == ContentStatus.Hidden, m.DeletedAt is not null, MenuId: m.Id)));
        }
        if (Of(ModerationTargetType.Comment) is { Count: > 0 } commentIds)
        {
            rows.AddRange((await db.Comments.AsNoTracking().Where(c => commentIds.Contains(c.Id)).ToListAsync(cancellationToken))
                .Select(c => new Row(ModerationTargetType.Comment, c.Id, c.UserId, Short(c.Text), c.Text, c.IsHidden, c.IsDeleted, c.RecipeId, c.BlogPostId, c.MenuSetId)));
        }

        var photos = new Dictionary<Guid, List<Guid>>();
        if (Of(ModerationTargetType.Review) is { Count: > 0 } reviewIds)
        {
            var reviews = await db.Reviews.IgnoreQueryFilters().AsNoTracking().Include(v => v.Photos).Where(v => reviewIds.Contains(v.Id)).ToListAsync(cancellationToken);
            rows.AddRange(reviews.Select(v => new Row(
                ModerationTargetType.Review, v.Id, v.UserId, Short(v.Text), v.Text, v.IsHidden, v.DeletedAt is not null, RecipeId: v.RecipeId)));
            photos = reviews.ToDictionary(v => v.Id, v => v.Photos.OrderBy(p => p.Order).Select(p => p.MediaId).ToList());
        }
        if (Of(ModerationTargetType.User) is { Count: > 0 } userIds)
        {
            rows.AddRange((await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.DisplayName, u.Bio, u.Status }).ToListAsync(cancellationToken))
                .Select(u => new Row(ModerationTargetType.User, u.Id, u.Id, u.DisplayName, u.Bio, false, u.Status == UserStatus.Deactivated)));
        }

        var authors = await loader.LoadActiveAuthorsAsync(rows.Select(r => r.AuthorId).Distinct().ToList(), cancellationToken);
        var pages = await links.LoadAsync(rows.Select(r => r.RecipeId), rows.Select(r => r.PostId), rows.Select(r => r.MenuId), cancellationToken);
        var media = await loader.LoadMediaAsync(photos.Values.SelectMany(p => p).Distinct().ToList(), cancellationToken);

        return rows.ToDictionary(r => (r.Type, r.Id), r => new ModeratedItemDto(
            r.Type, r.Id, authors.GetValueOrDefault(r.AuthorId), r.Label, r.Text,
            photos.GetValueOrDefault(r.Id, []).Select(id => media.GetValueOrDefault(id)).OfType<MediaRefDto>().ToList(),
            (r.RecipeId ?? r.PostId ?? r.MenuId) is { } pageId ? pages.GetValueOrDefault(pageId) : null,
            r.IsHidden, r.IsDeleted));
    }

    private IQueryable<Recipe> Recipes(bool withContent)
        => withContent
            ? db.Recipes.IgnoreQueryFilters().Include(r => r.Steps).Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            : db.Recipes.IgnoreQueryFilters();

    private IQueryable<Domain.Menus.MenuSet> Menus(bool withContent)
        => withContent
            ? db.MenuSets.IgnoreQueryFilters().Include(m => m.Sections).ThenInclude(s => s.Items)
            : db.MenuSets.IgnoreQueryFilters();

    private static string Short(string text) => text.Length <= LabelLength ? text : text[..(LabelLength - 1)].TrimEnd() + "…";

    private sealed record Row(
        ModerationTargetType Type, Guid Id, Guid AuthorId, string Label, string? Text, bool IsHidden, bool IsDeleted,
        Guid? RecipeId = null, Guid? PostId = null, Guid? MenuId = null);
}
