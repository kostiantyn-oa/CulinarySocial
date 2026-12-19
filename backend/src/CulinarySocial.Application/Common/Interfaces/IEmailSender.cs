namespace CulinarySocial.Application.Common.Interfaces;

public sealed record EmailMessage(string To, string Subject, string Body);

/// <summary>Надсилання листів. Поки що реалізація пише лист у консоль; реальний SMTP — пізніше.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
