using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Common;

namespace CulinarySocial.Application.Features.Recipes.Common;

// Спільне для блогу й сетів меню

public sealed record TagRefDto(string Slug, string Name);

/// <summary>Тег у фільтрі списку — з кількістю записів за ним.</summary>
public sealed record TagCountDto(string Slug, string Name, int Count);

/// <summary>Лічильники вкладок Студії: «Усі / Чернетки / Опубліковані / Приховані».</summary>
public sealed record StudioContentCountsDto(int All, int Draft, int Published, int Hidden)
{
    public static StudioContentCountsDto From(IReadOnlyDictionary<ContentStatus, int> counts) => new(
        counts.Values.Sum(),
        counts.GetValueOrDefault(ContentStatus.Draft),
        counts.GetValueOrDefault(ContentStatus.Published),
        counts.GetValueOrDefault(ContentStatus.Hidden));
}

/// <summary>Чернетку бачить лише автор, прихований запис — автор і модератори; іншим — 404 (як у рецептів).</summary>
internal static class ContentAccess
{
    public static bool CanView(ContentStatus status, Guid authorId, ICurrentUser user)
        => status == ContentStatus.Published
            || user.UserId == authorId
            || (status == ContentStatus.Hidden && RecipeAccess.IsModerator(user));
}
