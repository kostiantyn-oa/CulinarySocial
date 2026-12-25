using CulinarySocial.Application.Features.Assistant;
using CulinarySocial.Application.Features.Me;
using CulinarySocial.Application.Features.Verification;
using MediatR;

namespace CulinarySocial.Api.Startup;

/// <summary>
/// Раз на годину: знеособлює акаунти через 30 днів після видалення, видаляє фото дипломів через 30 днів після рішення
/// і прибирає застарілий кеш ШІ.
/// </summary>
internal sealed class AccountCleanupService(IServiceScopeFactory scopeFactory, ILogger<AccountCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var count = await sender.Send(new AnonymizeExpiredAccountsCommand(), stoppingToken);
                if (count > 0)
                {
                    logger.LogInformation("Знеособлено видалених акаунтів: {Count}", count);
                }
                await sender.Send(new DeleteOldVerificationPhotosCommand(), stoppingToken);
                await sender.Send(new DeleteExpiredAiCacheCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // помилка однієї спроби не зупиняє застосунок — повторимо за годину
                logger.LogError(ex, "Фонове прибирання не вдалося.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
