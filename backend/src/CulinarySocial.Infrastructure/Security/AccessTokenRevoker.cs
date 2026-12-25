using System.Collections.Concurrent;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Infrastructure.Security;

/// <summary>
/// У пам'яті, без БД: запис потрібен лише доти, доки живі старі access-токени (15 хв), а нових заблокований не отримає.
/// Перезапуск сервера втратить записи — найгірший наслідок: токен доживе свої хвилини. Для кількох серверів — Redis.
/// </summary>
internal sealed class AccessTokenRevoker(IOptions<JwtOptions> options, TimeProvider timeProvider) : IAccessTokenRevoker
{
    private readonly ConcurrentDictionary<Guid, DateTime> _revokedAt = new();

    public void RevokeAll(Guid userId)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expired = now.AddMinutes(-options.Value.AccessTokenMinutes - 1);
        foreach (var (id, at) in _revokedAt)
        {
            if (at < expired)
            {
                _revokedAt.TryRemove(id, out _);
            }
        }
        _revokedAt[userId] = now;
    }

    /// <summary>У JWT час із точністю до секунди, тож токен, виданий тієї самої секунди, теж не діє.</summary>
    public bool IsRevoked(Guid userId, DateTime issuedAtUtc) => _revokedAt.TryGetValue(userId, out var at) && issuedAtUtc <= at;

    public DateTime GetValidFrom(Guid userId, DateTime nowUtc)
        => _revokedAt.TryGetValue(userId, out var at) && nowUtc < at.AddSeconds(1) ? at.AddSeconds(1) : nowUtc;
}
