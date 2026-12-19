using System.Security.Cryptography;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Google;

/// <summary>
/// @username для нового Google-користувача: транслітероване ім'я з профілю («Олена Коваль» → olena_koval).
/// Не з email — username публічний, і з нього не має вгадуватися пошта.
/// Немає придатного імені → «user» + 6 випадкових символів. Зайнято → суфікс _2, _3…
/// </summary>
internal sealed class UserNameGenerator(IApplicationDbContext db)
{
    private const string RandomAlphabet = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const int MaxLength = UserConstraints.UserNameMaxLength;

    public async Task<string> GenerateAsync(string? displayName, CancellationToken cancellationToken)
    {
        var baseName = CreateBase(displayName);
        if (baseName is not null)
        {
            if (!await IsTakenAsync(baseName, cancellationToken))
            {
                return baseName;
            }

            for (var n = 2; n <= 99; n++)
            {
                var suffix = $"_{n}";
                var candidate = baseName[..Math.Min(baseName.Length, MaxLength - suffix.Length)].TrimEnd('_', '.') + suffix;
                if (!await IsTakenAsync(candidate, cancellationToken))
                {
                    return candidate;
                }
            }
        }

        string random;
        do
        {
            random = RandomFallback();
        }
        while (await IsTakenAsync(random, cancellationToken));

        return random;
    }

    /// <summary>Кандидат з імені або null, якщо з імені не вийде коректний @username.</summary>
    public static string? CreateBase(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        var slug = Transliteration.Slugify(displayName, '_');
        if (slug.Length > MaxLength)
        {
            slug = slug[..MaxLength].TrimEnd('_');
        }

        return UserNameRules.IsValidFormat(slug) && !UserNameRules.IsReserved(slug) ? slug : null;
    }

    public static string RandomFallback() => "user" + RandomNumberGenerator.GetString(RandomAlphabet, 6);

    private Task<bool> IsTakenAsync(string userName, CancellationToken cancellationToken)
        => db.Users.AnyAsync(u => u.UserName == userName, cancellationToken);
}
