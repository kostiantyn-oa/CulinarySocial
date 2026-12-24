using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Будує картки за списком id, зберігаючи порядок списку. Схема для всіх списків:
/// 1) запит з фільтрами/сортуванням повертає лише id сторінки; 2) тут — дані карток, автори, фото.
/// Так сортування не губиться після JOIN, а кожен запит простий і використовує індекси.
/// </summary>
internal sealed class RecipeCardLoader(IApplicationDbContext db, IFileStorage fileStorage)
{
    public async Task<IReadOnlyList<RecipeCardDto>> LoadAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var idList = ids.Distinct().ToList();
        var rows = await db.Recipes.AsNoTracking()
            .Where(r => idList.Contains(r.Id))
            .Select(r => new
            {
                r.Id, r.Slug, r.Title, r.Description, r.CoverId, r.AuthorId, r.Difficulty,
                r.PrepMinutes, r.CookMinutes, r.Servings, r.RatingAverage, r.RatingCount, r.LikesCount,
                r.IsSignature, r.IsVegan, r.IsVegetarian, r.IsGlutenFree, r.IsLactoseFree, r.AllergenSlugs,
                r.Status, r.PublishedAt, r.UpdatedAt,
            })
            .ToListAsync(cancellationToken);

        var authors = await LoadAuthorsAsync(rows.Select(r => r.AuthorId).Distinct().ToList(), cancellationToken);
        var covers = await LoadMediaAsync(rows.Where(r => r.CoverId.HasValue).Select(r => r.CoverId!.Value).ToList(), cancellationToken);
        var byId = rows.ToDictionary(r => r.Id);

        return ids
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .Select(r => new RecipeCardDto(
                r.Id,
                r.Slug,
                r.Title,
                r.Description,
                r.CoverId is { } coverId ? covers.GetValueOrDefault(coverId) : null,
                authors[r.AuthorId],
                r.Difficulty,
                r.PrepMinutes is null && r.CookMinutes is null ? null : (r.PrepMinutes ?? 0) + (r.CookMinutes ?? 0),
                r.Servings,
                r.RatingAverage,
                r.RatingCount,
                r.LikesCount,
                r.IsSignature,
                r.IsVegan,
                r.IsVegetarian,
                r.IsGlutenFree,
                r.IsLactoseFree,
                r.AllergenSlugs,
                r.Status,
                r.PublishedAt,
                r.UpdatedAt))
            .ToList();
    }

    public async Task<Dictionary<Guid, AuthorSummaryDto>> LoadAuthorsAsync(List<Guid> userIds, CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                u.DisplayName,
                u.AvatarId,
                IsVerified = db.UserRoles.Any(ur => ur.UserId == u.Id && ur.Role == Role.Chef),
            })
            .ToListAsync(cancellationToken);

        var avatars = await LoadMediaAsync(users.Where(u => u.AvatarId.HasValue).Select(u => u.AvatarId!.Value).ToList(), cancellationToken);

        return users.ToDictionary(
            u => u.Id,
            u => new AuthorSummaryDto(
                u.Id,
                u.UserName,
                u.DisplayName,
                u.AvatarId is { } avatarId ? avatars.GetValueOrDefault(avatarId)?.Url : null,
                u.IsVerified));
    }

    /// <summary>
    /// Автори відгуків і коментарів: видалені (деактивовані/знеособлені) акаунти не потрапляють
    /// у словник — фронтенд показує «Видалений користувач» без посилання на профіль.
    /// </summary>
    public async Task<Dictionary<Guid, AuthorSummaryDto>> LoadActiveAuthorsAsync(List<Guid> userIds, CancellationToken cancellationToken)
    {
        var active = await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.Status != UserStatus.Deactivated)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        return await LoadAuthorsAsync(active, cancellationToken);
    }

    /// <summary>Теги в порядку довідника.</summary>
    public async Task<IReadOnlyList<(Guid Id, TagRefDto Tag)>> LoadTagsAsync(IEnumerable<Guid> tagIds, CancellationToken cancellationToken)
    {
        var ids = tagIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        var tags = await db.Tags.AsNoTracking().Where(t => ids.Contains(t.Id)).OrderBy(t => t.SortOrder)
            .Select(t => new { t.Id, t.Slug, t.Name }).ToListAsync(cancellationToken);
        return tags.Select(t => (t.Id, new TagRefDto(t.Slug, t.Name))).ToList();
    }

    public async Task<Dictionary<Guid, MediaRefDto>> LoadMediaAsync(List<Guid> mediaIds, CancellationToken cancellationToken)
    {
        if (mediaIds.Count == 0)
        {
            return new Dictionary<Guid, MediaRefDto>();
        }

        var media = await db.MediaFiles.AsNoTracking()
            .Where(m => mediaIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Path, m.Width, m.Height })
            .ToListAsync(cancellationToken);

        return media.ToDictionary(m => m.Id, m => new MediaRefDto(m.Id, fileStorage.GetPublicUrl(m.Path), m.Width, m.Height));
    }
}
