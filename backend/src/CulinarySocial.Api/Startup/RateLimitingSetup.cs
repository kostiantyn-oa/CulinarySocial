using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Startup;

/// <summary>Назви політик для [EnableRateLimiting(...)].</summary>
public static class RateLimitPolicies
{
    /// <summary>Вхід, реєстрація, листи, скидання пароля: 10 запитів на хвилину з IP.</summary>
    public const string Auth = "auth";

    /// <summary>Оновлення сесії: 30 на хвилину з IP (кілька вкладок + автооновлення).</summary>
    public const string Refresh = "refresh";
}

internal static class RateLimitingSetup
{
    public static void AddAppRateLimiting(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.Auth, context => FixedWindowByIp(context, permitLimit: 10));
            options.AddPolicy(RateLimitPolicies.Refresh, context => FixedWindowByIp(context, permitLimit: 30));

            // 429 теж у форматі ProblemDetails + заголовок Retry-After
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Забагато запитів.",
                        Detail = "Зачекайте хвилину і спробуйте знову.",
                    },
                });
            };
        });

    private static RateLimitPartition<string> FixedWindowByIp(HttpContext context, int permitLimit)
        => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
}
