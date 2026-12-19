using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Auth.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : IRequest;

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator() => RuleFor(x => x.Email).NotEmpty().WithMessage("Вкажіть email.");
}

/// <summary>
/// Лист із посиланням на скидання пароля (дійсне 1 годину). Відповідь однакова, є такий email чи ні —
/// інакше форму можна було б використати для перевірки, хто зареєстрований.
/// Google-користувачі без пароля теж можуть так задати пароль.
/// </summary>
internal sealed class ForgotPasswordCommandHandler(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    IEmailSender emailSender,
    IOptions<AppOptions> appOptions,
    TimeProvider timeProvider)
    : IRequestHandler<ForgotPasswordCommand>
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public async Task Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null)
        {
            return;
        }

        var old = await db.EmailTokens
            .Where(t => t.UserId == user.Id && t.Type == EmailTokenType.PasswordReset)
            .ToListAsync(cancellationToken);
        db.EmailTokens.RemoveRange(old);

        var token = opaqueTokenService.Generate();
        db.EmailTokens.Add(new EmailToken(
            user.Id, EmailTokenType.PasswordReset, opaqueTokenService.Hash(token), timeProvider.GetUtcNow().Add(Lifetime)));
        await db.SaveChangesAsync(cancellationToken);

        var link = $"{appOptions.Value.FrontendUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";
        var body =
            $"Вітаємо, {user.DisplayName}!\n\n" +
            $"Щоб задати новий пароль, перейдіть за посиланням (дійсне 1 годину):\n{link}\n\n" +
            "Якщо ви не запитували скидання пароля — проігноруйте цей лист, пароль не зміниться.";
        await emailSender.SendAsync(new EmailMessage(user.Email, "Відновлення пароля · CulinarySocial", body), cancellationToken);
    }
}
