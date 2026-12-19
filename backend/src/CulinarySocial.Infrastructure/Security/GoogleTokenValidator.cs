using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Infrastructure.Security;

/// <summary>
/// Перевірка Google ID-токена бібліотекою Google.Apis.Auth: підпис (публічні ключі Google),
/// issuer, термін дії та audience = наш Client ID. Client Secret для цієї схеми не потрібен.
/// </summary>
internal sealed class GoogleTokenValidator(IOptions<GoogleOptions> options, ILogger<GoogleTokenValidator> logger)
    : IGoogleTokenValidator
{
    public async Task<GoogleUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        var clientId = options.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            logger.LogError("Google:ClientId не задано — вхід через Google недоступний.");
            return null;
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [clientId],
                // невеликий запас на розбіжність годинників ПК і серверів Google
                IssuedAtClockTolerance = TimeSpan.FromMinutes(1),
                ExpirationTimeClockTolerance = TimeSpan.FromMinutes(1),
            });

            return new GoogleUserInfo(payload.Subject, payload.Email, payload.EmailVerified, payload.Name);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning("Недійсний Google ID-токен: {Reason}", ex.Message);
            return null;
        }
    }
}
