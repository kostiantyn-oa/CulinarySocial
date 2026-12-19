using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Validation;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.ResetPassword;

public sealed record ResetPasswordCommand(string Token, string NewPassword) : IRequest;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("Немає токена скидання пароля.");
        RuleFor(x => x.NewPassword).StrongPassword();
    }
}

/// <summary>
/// Новий пароль за токеном із листа. Після скидання завершуються всі сесії (якщо пароль змінюють
/// через підозру на злам — зловмисника буде викинуто), а email вважається підтвердженим: лист дійшов.
/// </summary>
internal sealed class ResetPasswordCommandHandler(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
    : IRequestHandler<ResetPasswordCommand>
{
    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var stored = await EmailTokenLookup.FindValidAsync(
            db, opaqueTokenService, request.Token, EmailTokenType.PasswordReset, now, cancellationToken);

        var user = await db.Users.FirstAsync(u => u.Id == stored.UserId, cancellationToken);
        user.SetPasswordHash(passwordHasher.Hash(request.NewPassword));
        user.ConfirmEmail();
        db.EmailTokens.Remove(stored);

        var sessions = await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.Revoke(now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
