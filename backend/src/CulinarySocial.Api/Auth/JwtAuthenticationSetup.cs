using System.Text;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Application.Common.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CulinarySocial.Api.Auth;

internal static class JwtAuthenticationSetup
{
    public static void AddJwtAuthentication(this WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(JwtOptions.SectionName);

        // Перевірка конфігурації при старті: без секрету застосунок не запуститься
        builder.Services.AddOptions<JwtOptions>()
            .Bind(section)
            .Validate(o => o.Secret.Length >= 32, "Jwt:Secret має бути щонайменше 32 символи (задайте в user-secrets).")
            .Validate(o => o.AccessTokenMinutes > 0 && o.RefreshTokenDays > 0, "Терміни дії токенів мають бути додатними.")
            .ValidateOnStart();

        var jwt = section.Get<JwtOptions>() ?? new JwtOptions();

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Залишаємо короткі назви claims ("sub", "role") без перетворення на довгі URI
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30), // замість стандартних 5 хв — токен живе лише 15
                    NameClaimType = AppClaimTypes.UserName,
                    RoleClaimType = AppClaimTypes.Role,
                };
                // Підпис і термін уже перевірено; лишилося відсіяти токени щойно заблокованих
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var revoker = context.HttpContext.RequestServices.GetRequiredService<IAccessTokenRevoker>();
                        if (Guid.TryParse(context.Principal?.FindFirst(AppClaimTypes.UserId)?.Value, out var userId)
                            && revoker.IsRevoked(userId, context.SecurityToken.ValidFrom))
                        {
                            context.Fail("Сесію завершено.");
                        }
                        return Task.CompletedTask;
                    },
                };
            });
    }
}
