using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace CulinarySocial.Infrastructure.Security;

/// <summary>
/// Обгортка над PasswordHasher з ASP.NET Identity (PBKDF2 + сіль, формат v3).
/// Сам Identity не використовуємо — лише цей перевірений алгоритм хешування.
/// </summary>
internal sealed class PasswordHasherService : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    // Стандартна реалізація не використовує об'єкт користувача, тому передаємо null
    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public PasswordCheckResult Verify(string passwordHash, string providedPassword)
        => _hasher.VerifyHashedPassword(null!, passwordHash, providedPassword) switch
        {
            PasswordVerificationResult.Success => PasswordCheckResult.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheckResult.SuccessRehashNeeded,
            _ => PasswordCheckResult.Failed,
        };
}
