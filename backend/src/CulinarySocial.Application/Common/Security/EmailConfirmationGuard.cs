using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Common.Security;

/// <summary>
/// Відгуки й коментарі — лише з підтвердженим email (рішення етапу 5): менше спаму й ботів.
/// Лайки, підписки й збереження — без цієї вимоги.
/// </summary>
internal static class EmailConfirmationGuard
{
    public static async Task EnsureConfirmedAsync(IApplicationDbContext db, Guid userId, string message, CancellationToken cancellationToken)
    {
        var confirmed = await db.Users.Where(u => u.Id == userId).Select(u => u.EmailConfirmed).FirstOrDefaultAsync(cancellationToken);
        if (!confirmed)
        {
            throw new ForbiddenAccessException(message);
        }
    }
}
