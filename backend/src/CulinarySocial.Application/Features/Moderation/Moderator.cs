using System.Globalization;
using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

public sealed record SanctionInput(SanctionType Type, int? Days = null);

/// <summary>
/// Дії модерації. Кожна робить три речі разом: змінює об'єкт, пише в журнал і сповіщає автора з причиною.
/// Нічого не зберігає сама — усе піде одним SaveChanges обробника, тож дія без запису в журналі неможлива.
/// </summary>
internal sealed class Moderator(
    IApplicationDbContext db, ICurrentUser currentUser, Notifier notifier, IAccessTokenRevoker tokenRevoker, TimeProvider timeProvider)
{
    public const string AutoHideReason = "Автоматично після 5 скарг. Модератор ще перевірить.";

    public bool IsAdmin => currentUser.IsInRole(Role.Admin);

    /// <summary>Власний контент розглядає інший модератор; адміністратор може сам (як і заявки на верифікацію).</summary>
    public bool CanModerate(Guid authorId) => authorId != currentUser.UserId || IsAdmin;

    /// <summary>Модератора чи адміністратора може покарати лише адміністратор, себе — ніхто.</summary>
    public bool CanSanction(User user)
        => user.Id != currentUser.UserId && !user.IsDeactivated && (IsAdmin || !(user.HasRole(Role.Moderator) || user.HasRole(Role.Admin)));

    public void Hide(ModeratedContent content, string reason, bool automatic = false)
    {
        Require(content).Hide();
        Log(content, automatic ? ModerationActionType.AutoHidden : ModerationActionType.ContentHidden, reason, automatic);
        notifier.ContentModerated(NotificationType.ContentHidden, content.AuthorId, content.Entity, reason);
    }

    public void Restore(ModeratedContent content, string? reason, ModerationActionType? action = ModerationActionType.ContentRestored)
    {
        Require(content).Unhide();
        if (action is { } type)
        {
            Log(content, type, reason);
        }
        notifier.ContentModerated(NotificationType.ContentRestored, content.AuthorId, content.Entity, reason);
    }

    public async Task DeleteAsync(ModeratedContent content, string reason, CancellationToken cancellationToken)
    {
        Require(content);
        switch (content.Entity)
        {
            case Recipe recipe:
                db.Recipes.Remove(recipe); // interceptor → DeletedAt
                break;
            case BlogPost post:
                db.BlogPosts.Remove(post);
                break;
            case MenuSet menu:
                db.MenuSets.Remove(menu);
                break;
            case Review review:
                review.SetAuthorsChoice(false);
                db.Reviews.Remove(review);
                await notifier.ReviewDeletedAsync(review.Id, cancellationToken);
                break;
            case Comment comment:
                comment.Delete(timeProvider.GetUtcNow());
                await notifier.CommentDeletedAsync(comment.Id, cancellationToken);
                break;
        }
        Log(content, ModerationActionType.ContentDeleted, reason);
        notifier.ContentModerated(NotificationType.ContentDeleted, content.AuthorId, content.Entity, reason);
    }

    public async Task SanctionAsync(User user, SanctionInput input, string reason, CancellationToken cancellationToken)
    {
        if (!CanSanction(user))
        {
            throw new ForbiddenAccessException(user.Id == currentUser.UserId
                ? "До себе санкції застосувати не можна."
                : user.IsDeactivated ? "Цей акаунт уже видалено." : "Санкції до модераторів застосовує лише адміністратор.");
        }

        var now = timeProvider.GetUtcNow();
        var sanction = new UserSanction(user.Id, input.Type, input.Days, reason, currentUser.UserId!.Value, now);
        db.UserSanctions.Add(sanction);

        if (!sanction.IsBlock)
        {
            Log(user, ModerationActionType.UserWarned, reason);
            notifier.UserModerated(NotificationType.Warning, user.Id, reason);
            return;
        }

        user.Block(sanction.Until, sanction.Reason);
        var term = sanction.Until is { } until
            ? $"До {TimeZoneInfo.ConvertTime(until, KyivTime.Zone).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)}. "
            : "Безстроково. ";
        Log(user, ModerationActionType.UserBlocked, term + reason);
        notifier.UserModerated(NotificationType.Blocked, user.Id, term + reason);

        // Сесії завершуємо одразу: і довгі refresh-токени в БД, і ще чинні 15-хвилинні access-токени
        foreach (var token in await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null).ToListAsync(cancellationToken))
        {
            token.Revoke(now);
        }
        tokenRevoker.RevokeAll(user.Id);
    }

    public void Unblock(User user, string? reason)
    {
        if (!CanSanction(user))
        {
            throw new ForbiddenAccessException("Розблокувати модератора може лише адміністратор.");
        }
        if (user.Status != UserStatus.Blocked)
        {
            throw new ConflictException("Користувача не заблоковано.");
        }
        user.Unblock();
        Log(user, ModerationActionType.UserUnblocked, reason);
    }

    public void Log(ModeratedContent content, ModerationActionType action, string? reason, bool automatic = false)
        => Log(action, content.Type, content.Id, content.Label, reason, automatic);

    public void Log(User user, ModerationActionType action, string? reason)
        => Log(action, ModerationTargetType.User, user.Id, $"{user.DisplayName} (@{user.UserName})", reason);

    public void Log(ModerationActionType action, ModerationTargetType type, Guid id, string label, string? reason, bool automatic = false)
        => db.ModerationActions.Add(new ModerationAction(automatic ? null : currentUser.UserId, action, type, id, label, reason, timeProvider.GetUtcNow()));

    private static IModerated Require(ModeratedContent content)
        => content.IsDeleted ? throw new ConflictException("Цей запис уже видалено.")
            : content.Moderated ?? throw new DomainException("Профіль не можна приховати чи видалити — лише попередити або заблокувати.");
}
