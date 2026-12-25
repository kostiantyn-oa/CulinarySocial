using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Features.Auth.Common;

internal static class AccountStatusGuard
{
    /// <summary>Заблокований або деактивований акаунт не може отримати нову сесію.</summary>
    public static void EnsureCanSignIn(User user, DateTimeOffset now)
    {
        if (user.IsBlocked(now))
        {
            var until = user.BlockedUntil is { } date
                ? $" до {TimeZoneInfo.ConvertTime(date, KyivTime.Zone):dd.MM.yyyy HH:mm} (за Києвом)"
                : " безстроково";
            var reason = user.BlockReason is { } text ? $" Причина: {text}" : string.Empty;
            throw new ForbiddenAccessException($"Акаунт заблоковано{until}.{reason}");
        }

        if (user.Status == UserStatus.Deactivated)
        {
            throw new ForbiddenAccessException("Акаунт деактивовано.");
        }
    }

    /// <summary>
    /// Вхід паролем або через Google: видалений акаунт протягом 30 днів відновлюється,
    /// але лише за явної згоди (restore = true), інакше — 409, і фронтенд питає користувача.
    /// </summary>
    public static void EnsureCanSignIn(User user, DateTimeOffset now, bool restore)
    {
        if (user.IsDeactivated)
        {
            if (!user.CanBeRestored(now))
            {
                throw new ForbiddenAccessException("Акаунт видалено.");
            }
            if (!restore)
            {
                throw new AccountDeactivatedException(user.DeactivatedAt!.Value.AddDays(UserConstraints.RestoreDays));
            }

            user.Restore(now);
        }

        EnsureCanSignIn(user, now);
    }
}
