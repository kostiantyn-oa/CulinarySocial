namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>Дані з перевіреного Google ID-токена.</summary>
public sealed record GoogleUserInfo(string Subject, string Email, bool EmailVerified, string? Name);

public interface IGoogleTokenValidator
{
    /// <summary>Перевіряє підпис, термін дії та audience (наш Client ID). null — токен недійсний.</summary>
    Task<GoogleUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}
