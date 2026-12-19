using CulinarySocial.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace CulinarySocial.Infrastructure.Email;

/// <summary>Режим розробки: лист не надсилається, а виводиться в консоль бекенда.</summary>
internal sealed class ConsoleEmailSender(ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "\n==================== ЛИСТ ====================\nКому: {To}\nТема: {Subject}\n\n{Body}\n==============================================",
            message.To, message.Subject, message.Body);
        return Task.CompletedTask;
    }
}
