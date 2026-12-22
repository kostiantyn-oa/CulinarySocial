using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Соціальні дії (лайк, відгук) — лише над опублікованим рецептом активного автора.
/// Чернетку чи прихований рецепт «не існує» для інших — 404, як і на сторінці рецепта.
/// </summary>
internal static class PublicRecipes
{
    public static IQueryable<Recipe> Query(IApplicationDbContext db)
        => db.Recipes.Where(r => r.Status == RecipeStatus.Published
            && db.Users.Any(u => u.Id == r.AuthorId && u.Status != UserStatus.Deactivated));

    public static async Task<(Guid Id, Guid AuthorId)> GetAsync(IApplicationDbContext db, Guid recipeId, CancellationToken cancellationToken)
    {
        var recipe = await Query(db).AsNoTracking()
            .Where(r => r.Id == recipeId)
            .Select(r => new { r.Id, r.AuthorId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Рецепт не знайдено.");
        return (recipe.Id, recipe.AuthorId);
    }
}
