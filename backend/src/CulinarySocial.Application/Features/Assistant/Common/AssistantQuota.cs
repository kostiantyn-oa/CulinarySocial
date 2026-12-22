using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Assistant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Assistant.Common;

/// <param name="Remaining">Скільки відповідей ШІ лишилося сьогодні</param>
/// <param name="ResetsAt">Коли ліміт оновиться (північ за UTC — як і квота OpenRouter)</param>
/// <param name="IsAvailable">false — помічника вимкнено або вичерпано ліміт сайту</param>
/// <param name="IsMock">Тестовий режим: відповіді готові, а не від ШІ</param>
public sealed record AssistantQuotaDto(int Limit, int Remaining, DateTimeOffset ResetsAt, bool IsAvailable, bool IsMock);

/// <summary>
/// Денні ліміти рахуються з журналу — окремий лічильник міг би з ним розійтися.
/// Користувачеві зараховуються лише отримані відповіді: за збій сервісу чи відповідь із кешу він не платить.
/// Для сайту рахується кожне звернення, зокрема повторні спроби: так само рахує OpenRouter.
/// </summary>
internal sealed class AssistantQuota(
    IApplicationDbContext db, IAiAssistantClient client, IOptionsSnapshot<AssistantOptions> options, TimeProvider timeProvider)
{
    private readonly AssistantOptions _options = options.Value;

    public async Task<AssistantQuotaDto> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var remaining = Math.Max(0, _options.UserDailyLimit - await CountUserAsync(userId, cancellationToken));
        var available = _options.Enabled && (client.IsMock || await CountGlobalAsync(cancellationToken) < _options.GlobalDailyLimit);
        return new AssistantQuotaDto(_options.UserDailyLimit, remaining, ResetsAt, available, client.IsMock);
    }

    /// <returns>Скільки лишиться після ще однієї відповіді</returns>
    public async Task<int> EnsureAvailableAsync(Guid userId, CancellationToken cancellationToken)
    {
        var used = await CountUserAsync(userId, cancellationToken);
        if (used >= _options.UserDailyLimit)
        {
            throw new AssistantException(
                AssistantError.UserLimit,
                $"Ви використали всі {_options.UserDailyLimit} запитів до Culinary Assistant на сьогодні. Пошук, порції та список покупок працюють далі.",
                ResetsAt);
        }
        if (!client.IsMock && await CountGlobalAsync(cancellationToken) >= _options.GlobalDailyLimit)
        {
            throw new AssistantException(
                AssistantError.ServiceLimit,
                "Culinary Assistant на сьогодні вичерпав ліміт запитів. Спробуйте завтра.",
                ResetsAt);
        }
        return _options.UserDailyLimit - used - 1;
    }

    private DateTimeOffset DayStart => new(timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
    private DateTimeOffset ResetsAt => DayStart.AddDays(1);

    private Task<int> CountUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var since = DayStart;
        return db.AiRequestLogs.CountAsync(
            l => l.UserId == userId && l.CreatedAt >= since && !l.CacheHit && l.Status == AiRequestStatus.Success, cancellationToken);
    }

    private Task<int> CountGlobalAsync(CancellationToken cancellationToken)
    {
        var since = DayStart;
        return db.AiRequestLogs.Where(l => l.CreatedAt >= since && !l.IsMock).SumAsync(l => l.Attempts, cancellationToken);
    }
}
