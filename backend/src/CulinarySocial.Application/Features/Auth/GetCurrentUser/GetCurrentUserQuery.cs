using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<UserResponse>;

internal sealed class GetCurrentUserQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, AvatarUrlResolver avatars)
    : IRequestHandler<GetCurrentUserQuery, UserResponse>
{
    public async Task<UserResponse> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();

        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            // токен дійсний, але користувача вже немає — для клієнта це «не автентифікований»
            ?? throw new UnauthorizedException();

        return UserResponse.From(user, await avatars.GetAsync(user.AvatarId, cancellationToken));
    }
}
