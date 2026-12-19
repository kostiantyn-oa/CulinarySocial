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
}
