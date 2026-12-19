using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.ResendConfirmation;

/// <summary>Новий лист підтвердження для поточного користувача (попереднє посилання перестає діяти).</summary>
public sealed record ResendConfirmationCommand : IRequest;

internal sealed class ResendConfirmationCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    EmailConfirmationService emailConfirmation)
    : IRequestHandler<ResendConfirmationCommand>
{
    public async Task Handle(ResendConfirmationCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

        if (user.EmailConfirmed)
        {
            throw new DomainException("Email уже підтверджено.");
        }

        var token = await emailConfirmation.CreateTokenAsync(user, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await emailConfirmation.SendAsync(user, token, cancellationToken);
    }
}
