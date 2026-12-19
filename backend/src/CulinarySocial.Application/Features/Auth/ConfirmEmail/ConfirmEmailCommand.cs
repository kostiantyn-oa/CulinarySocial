using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.ConfirmEmail;

public sealed record ConfirmEmailCommand(string Token) : IRequest;

public sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator() => RuleFor(x => x.Token).NotEmpty().WithMessage("Немає токена підтвердження.");
}

internal sealed class ConfirmEmailCommandHandler(
    IApplicationDbContext db,
    IOpaqueTokenService opaqueTokenService,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmEmailCommand>
{
    public async Task Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        var stored = await EmailTokenLookup.FindValidAsync(
            db, opaqueTokenService, request.Token, EmailTokenType.EmailConfirmation, timeProvider.GetUtcNow(), cancellationToken);

        var user = await db.Users.FirstAsync(u => u.Id == stored.UserId, cancellationToken);
        user.ConfirmEmail();
        db.EmailTokens.Remove(stored); // одноразовий

        await db.SaveChangesAsync(cancellationToken);
    }
}
