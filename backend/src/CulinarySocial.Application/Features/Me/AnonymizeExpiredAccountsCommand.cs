using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

/// <summary>
/// Фонова задача (раз на годину): акаунти, видалені понад 30 днів тому, знеособлюються.
/// Рецепти видаляються (м'яко), підписки, лайки (рецептів і коментарів), колекції, список покупок, «Мої версії» і сесії — повністю; відгуки й коментарі лишаються
/// з підписом «Видалений користувач». Обробляє порціями, щоб не тримати довгу транзакцію.
/// </summary>
public sealed record AnonymizeExpiredAccountsCommand(int BatchSize = 50) : IRequest<int>;

internal sealed class AnonymizeExpiredAccountsCommandHandler(IApplicationDbContext db, RecipeCounters counters, TimeProvider timeProvider)
    : IRequestHandler<AnonymizeExpiredAccountsCommand, int>
{
    public async Task<int> Handle(AnonymizeExpiredAccountsCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var threshold = now.AddDays(-UserConstraints.RestoreDays);

        var users = await db.Users
            .Include(u => u.SocialLinks)
            .Include(u => u.Allergens)
            .Include(u => u.Diets)
            .Include(u => u.DislikedIngredients)
            .Where(u => u.Status == UserStatus.Deactivated && u.AnonymizedAt == null && u.DeactivatedAt < threshold)
            .OrderBy(u => u.DeactivatedAt)
            .Take(request.BatchSize)
            .ToListAsync(cancellationToken);

        var likedRecipeIds = new List<Guid>();
        var savedRecipeIds = new List<Guid>();
        foreach (var user in users)
        {
            var id = user.Id;
            user.Anonymize(now);

            db.Recipes.RemoveRange(await db.Recipes.Where(r => r.AuthorId == id).ToListAsync(cancellationToken)); // м'яко
            var likes = await db.RecipeLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken);
            likedRecipeIds.AddRange(likes.Select(l => l.RecipeId));
            db.RecipeLikes.RemoveRange(likes);
            savedRecipeIds.AddRange(await db.CollectionRecipes
                .Where(x => db.Collections.Any(c => c.Id == x.CollectionId && c.UserId == id))
                .Select(x => x.RecipeId)
                .ToListAsync(cancellationToken));
            db.Collections.RemoveRange(await db.Collections.Where(c => c.UserId == id).ToListAsync(cancellationToken));
            db.ShoppingListItems.RemoveRange(await db.ShoppingListItems.Where(i => i.UserId == id).ToListAsync(cancellationToken));
            db.ShoppingListSources.RemoveRange(await db.ShoppingListSources.Where(s => s.UserId == id).ToListAsync(cancellationToken));
            db.RecipeAdaptations.RemoveRange(await db.RecipeAdaptations.Where(a => a.UserId == id).ToListAsync(cancellationToken));
            db.CommentLikes.RemoveRange(await db.CommentLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken));
            db.Follows.RemoveRange(await db.Follows.Where(f => f.FollowerId == id || f.FolloweeId == id).ToListAsync(cancellationToken));
            db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.EmailTokens.RemoveRange(await db.EmailTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.UserSettings.RemoveRange(await db.UserSettings.Where(s => s.UserId == id).ToListAsync(cancellationToken));
        }

        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshLikesAsync(likedRecipeIds, cancellationToken);
        await counters.RefreshSavesAsync(savedRecipeIds, cancellationToken);
        return users.Count;
    }
}
