using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

/// <summary>
/// Фонова задача (раз на годину): акаунти, видалені понад 30 днів тому, знеособлюються.
/// Рецепти видаляються (м'яко), підписки, лайки (рецептів і коментарів) і сесії — повністю; відгуки й коментарі лишаються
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
        foreach (var user in users)
        {
            var id = user.Id;
            user.Anonymize(now);

            db.Recipes.RemoveRange(await db.Recipes.Where(r => r.AuthorId == id).ToListAsync(cancellationToken)); // м'яко
            var likes = await db.RecipeLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken);
            likedRecipeIds.AddRange(likes.Select(l => l.RecipeId));
            db.RecipeLikes.RemoveRange(likes);
            db.CommentLikes.RemoveRange(await db.CommentLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken));
            db.Follows.RemoveRange(await db.Follows.Where(f => f.FollowerId == id || f.FolloweeId == id).ToListAsync(cancellationToken));
            db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.EmailTokens.RemoveRange(await db.EmailTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.UserSettings.RemoveRange(await db.UserSettings.Where(s => s.UserId == id).ToListAsync(cancellationToken));
        }

        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshLikesAsync(likedRecipeIds, cancellationToken);
        return users.Count;
    }
}
