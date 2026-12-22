using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Features.Auth.Common;

internal static class AccountStatusGuard
{
    private static readonly TimeZoneInfo KyivTimeZone =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Kyiv", out var zone) ? zone : TimeZoneInfo.Utc;

    /// <summary>Заблокований або деактивований акаунт не може отримати нову сесію.</summary>
    public static void EnsureCanSignIn(User user, DateTimeOffset now)
    {
        if (user.IsBlocked(now))
        {
            var until = user.BlockedUntil is { } date
                ? $" до {TimeZoneInfo.ConvertTime(date, KyivTimeZone):dd.MM.yyyy HH:mm} (за Києвом)"
                : " безстроково";
            throw new ForbiddenAccessException($"Акаунт заблоковано{until}.");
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
