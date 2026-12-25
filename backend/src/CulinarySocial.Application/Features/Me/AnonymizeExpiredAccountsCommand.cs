using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Blog;
using CulinarySocial.Application.Features.Media;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

/// <summary>
/// Фонова задача (раз на годину): акаунти, видалені понад 30 днів тому, знеособлюються.
/// Рецепти, пости й сети меню видаляються (м'яко); підписки, лайки, колекції, збережені сети, список покупок,
/// сповіщення, «Мої версії», профіль кухаря й заявки, аватар і фото дипломів, сесії — повністю; відгуки й коментарі лишаються з підписом «Видалений користувач». Обробляє порціями, щоб не тримати довгу транзакцію.
/// </summary>
public sealed record AnonymizeExpiredAccountsCommand(int BatchSize = 50) : IRequest<int>;

internal sealed class AnonymizeExpiredAccountsCommandHandler(
    IApplicationDbContext db, RecipeCounters counters, MediaCleaner mediaCleaner, TimeProvider timeProvider)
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
        var likedPostIds = new List<Guid>();
        var menuIds = new List<Guid>(); // сети, чиї лічильники зміняться
        var files = new List<string>();
        foreach (var user in users)
        {
            var id = user.Id;
            var personalPhotos = await db.VerificationRequests.Where(r => r.UserId == id).SelectMany(r => r.Photos).Select(p => p.MediaId).ToListAsync(cancellationToken);
            if (user.AvatarId is { } avatarId)
            {
                personalPhotos.Add(avatarId);
            }
            user.Anonymize(now);
            files.AddRange(await mediaCleaner.RemoveAsync(personalPhotos, cancellationToken));

            db.Recipes.RemoveRange(await db.Recipes.Where(r => r.AuthorId == id).ToListAsync(cancellationToken)); // м'яко
            var likes = await db.RecipeLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken);
            likedRecipeIds.AddRange(likes.Select(l => l.RecipeId));
            db.RecipeLikes.RemoveRange(likes);
            db.BlogPosts.RemoveRange(await db.BlogPosts.Where(p => p.AuthorId == id).ToListAsync(cancellationToken)); // м'яко
            var postLikes = await db.BlogPostLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken);
            likedPostIds.AddRange(postLikes.Select(l => l.BlogPostId));
            db.BlogPostLikes.RemoveRange(postLikes);
            db.MenuSets.RemoveRange(await db.MenuSets.Where(m => m.AuthorId == id).ToListAsync(cancellationToken)); // м'яко
            var menuLikes = await db.MenuSetLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken);
            var savedMenus = await db.SavedMenuSets.Where(s => s.UserId == id).ToListAsync(cancellationToken);
            menuIds.AddRange(menuLikes.Select(l => l.MenuSetId).Concat(savedMenus.Select(s => s.MenuSetId)));
            db.MenuSetLikes.RemoveRange(menuLikes);
            db.SavedMenuSets.RemoveRange(savedMenus);
            savedRecipeIds.AddRange(await db.CollectionRecipes
                .Where(x => db.Collections.Any(c => c.Id == x.CollectionId && c.UserId == id))
                .Select(x => x.RecipeId)
                .ToListAsync(cancellationToken));
            db.Collections.RemoveRange(await db.Collections.Where(c => c.UserId == id).ToListAsync(cancellationToken));
            db.ShoppingListItems.RemoveRange(await db.ShoppingListItems.Where(i => i.UserId == id).ToListAsync(cancellationToken));
            db.ShoppingListSources.RemoveRange(await db.ShoppingListSources.Where(s => s.UserId == id).ToListAsync(cancellationToken));
            db.RecipeAdaptations.RemoveRange(await db.RecipeAdaptations.Where(a => a.UserId == id).ToListAsync(cancellationToken));
            db.ChefProfiles.RemoveRange(await db.ChefProfiles.Where(p => p.UserId == id).ToListAsync(cancellationToken));
            db.VerificationRequests.RemoveRange(await db.VerificationRequests.Where(r => r.UserId == id).ToListAsync(cancellationToken));
            db.CommentLikes.RemoveRange(await db.CommentLikes.Where(l => l.UserId == id).ToListAsync(cancellationToken));
            db.Follows.RemoveRange(await db.Follows.Where(f => f.FollowerId == id || f.FolloweeId == id).ToListAsync(cancellationToken));
            db.Notifications.RemoveRange(await db.Notifications.Where(n => n.UserId == id || n.ActorId == id).ToListAsync(cancellationToken));
            db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.EmailTokens.RemoveRange(await db.EmailTokens.Where(t => t.UserId == id).ToListAsync(cancellationToken));
            db.UserSettings.RemoveRange(await db.UserSettings.Where(s => s.UserId == id).ToListAsync(cancellationToken));
        }

        await db.SaveChangesAsync(cancellationToken);
        await mediaCleaner.DeleteFilesAsync(files, cancellationToken);
        await counters.RefreshLikesAsync(likedRecipeIds, cancellationToken);
        await counters.RefreshSavesAsync(savedRecipeIds, cancellationToken);
        await PostCounters.RefreshLikesAsync(db, likedPostIds, cancellationToken);
        await MenuCounters.RefreshAsync(db, menuIds, cancellationToken);
        return users.Count;
    }
}
