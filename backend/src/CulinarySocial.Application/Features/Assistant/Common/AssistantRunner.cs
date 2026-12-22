using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Assistant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Assistant.Common;

/// <param name="RequestId">Id запису журналу — для оцінки «корисно / некорисно»</param>
/// <param name="Remaining">Скільки запитів лишилося сьогодні</param>
public sealed record AssistantMeta(Guid RequestId, bool FromCache, bool IsMock, int Remaining);

internal sealed record AssistantAnswer<T>(T Value, AssistantMeta Meta);

/// <summary>
/// Спільний конвеєр усіх сценаріїв ШІ: кеш → ліміти → запит → перевірка → (одна повторна спроба) → журнал → кеш.
/// Сценарій описує лише запит, схему й правила перевірки. У кеш потрапляє відповідь ШІ, а не готовий
/// результат: зіставлення з довідником і перевірка алергенів щоразу виконуються за свіжими даними.
/// </summary>
internal sealed class AssistantRunner(
    IApplicationDbContext db,
    IAiAssistantClient client,
    AssistantQuota quota,
    IOptionsSnapshot<AssistantOptions> options,
    TimeProvider timeProvider,
    ILogger<AssistantRunner> logger)
{
    private const int MaxAttempts = 2;
    /// <summary>Змінити, коли змінюються інструкції чи схеми: старі відповіді з кешу стануть недійсними</summary>
    private const string PromptVersion = "1";

    /// <param name="cacheKey">Рецепт + версія + параметри; null — не кешувати (чат)</param>
    /// <param name="isValid">Чи придатна відповідь: схема схемою, а зміст перевіряє код</param>
    public async Task<AssistantAnswer<T>> RunAsync<T>(
        Guid userId, AiPrompt prompt, string? cacheKey, Func<T, bool> isValid, CancellationToken cancellationToken)
        where T : class
    {
        if (!options.Value.Enabled)
        {
            throw new AssistantException(AssistantError.Unavailable, "Culinary Assistant зараз вимкнено.");
        }

        var started = Stopwatch.GetTimestamp();
        var hash = cacheKey is null ? null : Hash(prompt.Type, client.Model, cacheKey);
        if (hash is not null && await ReadCacheAsync(hash, isValid, cancellationToken) is { } cached)
        {
            var cacheLog = await LogAsync(userId, prompt.Type, cached.Model, AiRequestStatus.Success, 0, 0, started, cacheHit: true);
            var left = (await quota.GetAsync(userId, cancellationToken)).Remaining;
            return new AssistantAnswer<T>(cached.Value, new AssistantMeta(cacheLog.Id, true, client.IsMock, left));
        }

        var remaining = await quota.EnsureAvailableAsync(userId, cancellationToken);

        var attempts = 0;
        var tokens = 0;
        var status = AiRequestStatus.InvalidResponse;
        var model = client.Model;
        try
        {
            while (attempts < MaxAttempts)
            {
                attempts++;
                try
                {
                    var completion = await client.CompleteAsync(prompt, cancellationToken);
                    model = completion.Model;
                    tokens += completion.Tokens;
                    if (AiJson.TryRead<T>(completion.Content) is { } value && isValid(value))
                    {
                        status = AiRequestStatus.Success;
                        var log = await LogAsync(userId, prompt.Type, model, status, attempts, tokens, started, cacheHit: false);
                        if (hash is not null)
                        {
                            await WriteCacheAsync(hash, AiJson.Write(value), model);
                        }
                        return new AssistantAnswer<T>(value, new AssistantMeta(log.Id, false, client.IsMock, remaining));
                    }

                    status = AiRequestStatus.InvalidResponse;
                    logger.LogWarning("Помічник: відповідь не за схемою ({Type}, {Model}, спроба {Attempt}).", prompt.Type, model, attempts);
                }
                catch (AiClientException ex)
                {
                    status = ex.Failure == AiFailure.RateLimited ? AiRequestStatus.RateLimited : AiRequestStatus.Unavailable;
                    logger.LogWarning(ex, "Помічник: сервіс не відповів ({Type}, {Failure}, спроба {Attempt}).", prompt.Type, ex.Failure, attempts);
                    if (ex.Failure != AiFailure.Unavailable)
                    {
                        break;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // користувач закрив сторінку, але звернення до сервісу вже витратило квоту — записуємо
            await LogAsync(userId, prompt.Type, model, AiRequestStatus.Unavailable, attempts, tokens, started, cacheHit: false);
            throw;
        }

        await LogAsync(userId, prompt.Type, model, status, attempts, tokens, started, cacheHit: false);
        throw status switch
        {
            AiRequestStatus.InvalidResponse => new AssistantException(
                AssistantError.InvalidResponse, "Culinary Assistant не зміг відповісти на цей запит. Спробуйте ще раз або змініть його."),
            AiRequestStatus.RateLimited => new AssistantException(
                AssistantError.ServiceLimit, "Culinary Assistant отримав забагато запитів. Спробуйте за кілька хвилин."),
            _ => new AssistantException(
                AssistantError.Unavailable, "Culinary Assistant зараз недоступний. Спробуйте пізніше: решта сайту працює."),
        };
    }

    private async Task<(T Value, string Model)?> ReadCacheAsync<T>(string hash, Func<T, bool> isValid, CancellationToken cancellationToken)
        where T : class
    {
        var now = timeProvider.GetUtcNow();
        var row = await db.AiResponseCaches.AsNoTracking()
            .FirstOrDefaultAsync(c => c.KeyHash == hash && c.ExpiresAt > now, cancellationToken);
        return row is not null && AiJson.TryRead<T>(row.ResponseJson) is { } value && isValid(value) ? (value, row.Model) : null;
    }

    private async Task WriteCacheAsync(string hash, string json, string model)
    {
        var expiresAt = timeProvider.GetUtcNow().AddDays(options.Value.CacheDays);
        var row = await db.AiResponseCaches.FirstOrDefaultAsync(c => c.KeyHash == hash, CancellationToken.None);
        if (row is null)
        {
            row = new AiResponseCache(hash, json, model, expiresAt);
            db.AiResponseCaches.Add(row);
        }
        else
        {
            row.Refresh(json, model, expiresAt);
        }

        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException ex)
        {
            // той самий запит паралельно закешував хтось інший — відповідь уже є, помилка не для користувача
            logger.LogWarning(ex, "Помічник: не вдалося записати кеш.");
        }
    }

    private async Task<AiRequestLog> LogAsync(
        Guid userId, AiRequestType type, string model, AiRequestStatus status, int attempts, int tokens, long started, bool cacheHit)
    {
        var log = new AiRequestLog(
            userId, type, model, status, attempts, tokens,
            (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds, cacheHit, client.IsMock, timeProvider.GetUtcNow());
        db.AiRequestLogs.Add(log);
        await db.SaveChangesAsync(CancellationToken.None);
        return log;
    }

    internal static string Hash(AiRequestType type, string model, string cacheKey)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{PromptVersion}|{type}|{model}|{cacheKey}")));
}
