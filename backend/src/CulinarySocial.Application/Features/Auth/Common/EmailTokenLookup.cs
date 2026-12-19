using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Common;

internal static class EmailTokenLookup
{
    /// <summary>
    /// Шукає дійсний токен із листа. Невідомий, чужого типу або прострочений токен → 400 з помилкою поля «token»
    /// (однакове повідомлення, щоб не підказувати, що саме не так).
    /// </summary>
    public static async Task<EmailToken> FindValidAsync(
        IApplicationDbContext db,
        IOpaqueTokenService opaqueTokenService,
        string token,
        EmailTokenType type,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var hash = opaqueTokenService.Hash(token);
        var stored = await db.EmailTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Type == type, cancellationToken);

        if (stored is null || stored.IsExpired(now))
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure("token", "Посилання недійсне або застаріле. Запросіть новий лист."),
            });
        }

        return stored;
    }
}
