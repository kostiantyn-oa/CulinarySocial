using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Хто бачить рецепт: опублікований — усі; чернетку — лише автор (попередній перегляд);
/// прихований модератором — автор і модератори. Іншим відповідаємо 404, а не 403,
/// щоб не розкривати сам факт існування чернетки.
/// </summary>
internal static class RecipeAccess
{
    public static bool CanView(RecipeStatus status, Guid authorId, ICurrentUser user)
        => status == RecipeStatus.Published
            || (user.UserId is { } userId && userId == authorId)
            || (status == RecipeStatus.Hidden && IsModerator(user));

    public static bool IsModerator(ICurrentUser user) => user.IsInRole(Role.Moderator) || user.IsInRole(Role.Admin);
}
