using System.Globalization;
using System.Threading.RateLimiting;
using CulinarySocial.Application.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Startup;

/// <summary>Назви політик для [EnableRateLimiting(...)].</summary>
public static class RateLimitPolicies
{
    /// <summary>Вхід, реєстрація, листи, скидання пароля: 10 запитів на хвилину з IP.</summary>
    public const string Auth = "auth";

    /// <summary>Оновлення сесії: 30 на хвилину з IP (кілька вкладок + автооновлення).</summary>
    public const string Refresh = "refresh";

    /// <summary>Завантаження файлів: 30 на хвилину на користувача.</summary>
    public const string Upload = "upload";

    /// <summary>Відгуки й коментарі: 20 на хвилину на користувача — захист від спаму.</summary>
    public const string Write = "write";

    /// <summary>Перегляди рецептів: 60 на хвилину — щоб статистику не накручували скриптом.</summary>
    public const string View = "view";

    /// <summary>Culinary Assistant: 10 на хвилину на користувача (OpenRouter дозволяє 20 на весь сайт).</summary>
    public const string Assistant = "assistant";
}

internal static class RateLimitingSetup
{
    public static void AddAppRateLimiting(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.Auth, context => FixedWindowByIp(context, permitLimit: 10));
            options.AddPolicy(RateLimitPolicies.Refresh, context => FixedWindowByIp(context, permitLimit: 30));
            options.AddPolicy(RateLimitPolicies.Upload, context => FixedWindowByUser(context, permitLimit: 30));
            options.AddPolicy(RateLimitPolicies.Write, context => FixedWindowByUser(context, permitLimit: 20));
            options.AddPolicy(RateLimitPolicies.View, context => FixedWindowByUser(context, permitLimit: 60));
            options.AddPolicy(RateLimitPolicies.Assistant, context => FixedWindowByUser(context, permitLimit: 10));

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
        => FixedWindow("ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown"), permitLimit);

    /// <summary>Для авторизованих — окремий ліміт на кожного користувача, інакше — на IP.</summary>
    private static RateLimitPartition<string> FixedWindowByUser(HttpContext context, int permitLimit)
    {
        var userId = context.User.FindFirst(AppClaimTypes.UserId)?.Value;
        return userId is null ? FixedWindowByIp(context, permitLimit) : FixedWindow("user:" + userId, permitLimit);
    }

    private static RateLimitPartition<string> FixedWindow(string key, int permitLimit)
        => RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
}
