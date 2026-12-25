using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Notifications;

/// <summary>
/// Єдине місце, де вирішується, кого й про що сповістити. Лише додає рядки в контекст: зберігає їх той самий
/// SaveChanges, що й саму дію, тож сповіщення про незбережений відгук або навпаки — неможливе.
/// </summary>
internal sealed class Notifier(IApplicationDbContext db, TimeProvider timeProvider)
{
    /// <summary>
    /// Нове від автора — усім підписникам, які не вимкнули такі сповіщення. Викликається лише при першій публікації.
    /// Рядок на кожного підписника («fan-out on write»): публікація трохи дорожча, зате дзвіночок рахується миттєво.
    /// </summary>
    public async Task PublishedAsync(NotificationType type, Guid contentId, Guid authorId, CancellationToken cancellationToken)
    {
        var followers = await db.Follows
            .Where(f => f.FolloweeId == authorId && !db.UserSettings.Any(s => s.UserId == f.FollowerId && s.MuteNewContent))
            .Select(f => f.FollowerId)
            .ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();

        db.Notifications.AddRange(followers.Select(id => new Notification(id, type, authorId, now)
        {
            RecipeId = type == NotificationType.NewRecipe ? contentId : null,
            BlogPostId = type == NotificationType.NewPost ? contentId : null,
            MenuSetId = type == NotificationType.NewMenuSet ? contentId : null,
        }));
    }

    /// <summary>Відповідь — тому, кому відповіли; коментар — власнику контенту. Одна людина — одне сповіщення.</summary>
    /// <param name="repliedToId">null — кореневий коментар</param>
    public async Task CommentAddedAsync(Comment comment, Guid ownerId, Guid? repliedToId, CancellationToken cancellationToken)
    {
        var replyDelivered = repliedToId is { } userId
            && await AddAsync(userId, NotificationType.CommentReply, comment.UserId, cancellationToken, ForComment);
        if (!replyDelivered || repliedToId != ownerId)
        {
            await AddAsync(ownerId, NotificationType.NewComment, comment.UserId, cancellationToken, ForComment);
        }

        Notification ForComment(Guid to, NotificationType type, Guid? actor, DateTimeOffset now) => new(to, type, actor, now)
        {
            RecipeId = comment.RecipeId,
            BlogPostId = comment.BlogPostId,
            MenuSetId = comment.MenuSetId,
            CommentId = comment.Id,
        };
    }

    public Task ReviewAddedAsync(Review review, Guid recipeAuthorId, CancellationToken cancellationToken)
        => AddAsync(recipeAuthorId, NotificationType.NewReview, review.UserId, cancellationToken, (to, type, actor, now)
            => new Notification(to, type, actor, now) { RecipeId = review.RecipeId, ReviewId = review.Id });

    /// <summary>Лише про першу відповідь автора: виправлення одруківки в ній не сповіщає вдруге.</summary>
    public Task ReviewRepliedAsync(Review review, Guid recipeAuthorId, CancellationToken cancellationToken)
        => AddAsync(review.UserId, NotificationType.ReviewReply, recipeAuthorId, cancellationToken, (to, type, actor, now)
            => new Notification(to, type, actor, now) { RecipeId = review.RecipeId, ReviewId = review.Id });

    /// <summary>Знята й повернута позначка не сповіщає вдруге.</summary>
    public async Task AuthorsChoiceAsync(Review review, Guid recipeAuthorId, CancellationToken cancellationToken)
    {
        if (!await db.Notifications.AnyAsync(n => n.ReviewId == review.Id && n.Type == NotificationType.AuthorsChoice, cancellationToken))
        {
            await AddAsync(review.UserId, NotificationType.AuthorsChoice, recipeAuthorId, cancellationToken, (to, type, actor, now)
                => new Notification(to, type, actor, now) { RecipeId = review.RecipeId, ReviewId = review.Id });
        }
    }

    public Task FollowedAsync(Guid followerId, Guid followeeId, CancellationToken cancellationToken)
        => AddAsync(followeeId, NotificationType.NewFollower, followerId, cancellationToken, (to, type, actor, now) => new Notification(to, type, actor, now));

    /// <summary>Рішення надходить завжди — незалежно від налаштувань. Хто саме розглядав, не показуємо.</summary>
    public void VerificationReviewed(VerificationRequest request)
        => db.Notifications.Add(new Notification(
            request.UserId,
            request.Status == VerificationStatus.Approved ? NotificationType.VerificationApproved : NotificationType.VerificationRejected,
            actorId: null,
            timeProvider.GetUtcNow())
        {
            Text = request.ModeratorComment,
        });

    /// <summary>Рішення модерації щодо контенту: приховано, видалено, повернуто, відмовлено в повторній перевірці.</summary>
    public void ContentModerated(NotificationType type, Guid authorId, object content, string? reason)
    {
        var (recipeId, postId, menuId, reviewId, commentId) = content switch
        {
            Recipe r => ((Guid?)r.Id, (Guid?)null, (Guid?)null, (Guid?)null, (Guid?)null),
            BlogPost p => (null, p.Id, null, null, null),
            MenuSet m => (null, null, m.Id, null, null),
            Review v => (v.RecipeId, null, null, v.Id, null),
            Comment c => (c.RecipeId, c.BlogPostId, c.MenuSetId, null, c.Id),
            _ => throw new ArgumentException("Невідомий тип контенту.", nameof(content)),
        };
        db.Notifications.Add(new Notification(authorId, type, actorId: null, timeProvider.GetUtcNow())
        {
            RecipeId = recipeId,
            BlogPostId = postId,
            MenuSetId = menuId,
            ReviewId = reviewId,
            CommentId = commentId,
            Text = Limit(reason),
        });
    }

    /// <summary>Рішення щодо самого користувача: попередження, блокування, відхилена пропозиція інгредієнта.</summary>
    public void UserModerated(NotificationType type, Guid userId, string text)
        => db.Notifications.Add(new Notification(userId, type, actorId: null, timeProvider.GetUtcNow()) { Text = Limit(text) });

    // ---------- Подію скасовано — сповіщення прибираємо ----------

    /// <summary>Інакше «підписався — відписався — підписався» засипало б людину сповіщеннями.</summary>
    public Task UnfollowedAsync(Guid followerId, Guid followeeId, CancellationToken cancellationToken)
        => RemoveAsync(db.Notifications.Where(n => n.UserId == followeeId && n.ActorId == followerId && n.Type == NotificationType.NewFollower), cancellationToken);

    public Task CommentDeletedAsync(Guid commentId, CancellationToken cancellationToken)
        => RemoveAsync(db.Notifications.Where(n => n.CommentId == commentId), cancellationToken);

    public Task ReviewDeletedAsync(Guid reviewId, CancellationToken cancellationToken)
        => RemoveAsync(db.Notifications.Where(n => n.ReviewId == reviewId), cancellationToken);

    /// <returns>false — це власна дія або такі сповіщення вимкнено</returns>
    private async Task<bool> AddAsync(
        Guid userId, NotificationType type, Guid actorId, CancellationToken cancellationToken,
        Func<Guid, NotificationType, Guid?, DateTimeOffset, Notification> create)
    {
        if (userId == actorId)
        {
            return false;
        }

        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (settings?.Allows(type) == false)
        {
            return false;
        }

        db.Notifications.Add(create(userId, type, actorId, timeProvider.GetUtcNow()));
        return true;
    }

    private static string? Limit(string? text)
        => string.IsNullOrWhiteSpace(text) ? null
            : text.Length <= NotificationConstraints.TextMaxLength ? text.Trim() : text[..NotificationConstraints.TextMaxLength];

    private async Task RemoveAsync(IQueryable<Notification> query, CancellationToken cancellationToken)
        => db.Notifications.RemoveRange(await query.ToListAsync(cancellationToken));
}
