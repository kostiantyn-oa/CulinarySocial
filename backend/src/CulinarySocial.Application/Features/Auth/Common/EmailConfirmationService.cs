using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Auth.Common;

/// <summary>Лист із посиланням на підтвердження email (дійсне 24 год).</summary>
internal sealed class EmailConfirmationService(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    IEmailSender emailSender,
    IOptions<AppOptions> appOptions,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    /// <summary>Створює новий токен (старі токени підтвердження видаляються). Повертає токен для листа.</summary>
    public async Task<string> CreateTokenAsync(User user, CancellationToken cancellationToken)
    {
        var old = await db.EmailTokens
            .Where(t => t.UserId == user.Id && t.Type == EmailTokenType.EmailConfirmation)
            .ToListAsync(cancellationToken);
        db.EmailTokens.RemoveRange(old);

        var token = opaqueTokenService.Generate();
        db.EmailTokens.Add(new EmailToken(
            user.Id, EmailTokenType.EmailConfirmation, opaqueTokenService.Hash(token), timeProvider.GetUtcNow().Add(Lifetime)));
        return token;
    }

    /// <summary>Надсилає лист — викликати після успішного SaveChanges.</summary>
    public Task SendAsync(User user, string token, CancellationToken cancellationToken)
    {
        var link = $"{appOptions.Value.FrontendUrl.TrimEnd('/')}/confirm-email?token={Uri.EscapeDataString(token)}";
        var body =
            $"Вітаємо, {user.DisplayName}!\n\n" +
            $"Щоб публікувати рецепти, підтвердьте email за посиланням (дійсне 24 години):\n{link}\n\n" +
            "Якщо ви не реєструвалися — просто проігноруйте цей лист.";
        return emailSender.SendAsync(new EmailMessage(user.Email, "Підтвердження email · CulinarySocial", body), cancellationToken);
    }
}
