using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Application.Features.Chefs;
using CulinarySocial.Application.Features.Me;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Users;

public sealed record ProfileCountsDto(int Recipes, int Followers, int Following);

/// <summary>
/// Публічний профіль /u/{username}. Харчовий профіль сюди не потрапляє ніколи (він приватний).
/// </summary>
/// <param name="Chef">Лише для верифікованих кухарів</param>
public sealed record PublicProfileDto(
    Guid Id,
    string UserName,
    string DisplayName,
    string? AvatarUrl,
    string? Bio,
    string? City,
    IReadOnlyList<SocialLinkDto> SocialLinks,
    bool IsVerified,
    ChefProfileDto? Chef,
    DateTimeOffset JoinedAt,
    ProfileCountsDto Counts,
    bool IsMe,
    bool IsFollowedByMe);

public sealed record GetPublicProfileQuery(string UserName) : IRequest<PublicProfileDto>;

internal sealed class GetPublicProfileQueryHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    AvatarUrlResolver avatars)
    : IRequestHandler<GetPublicProfileQuery, PublicProfileDto>
{
    public async Task<PublicProfileDto> Handle(GetPublicProfileQuery request, CancellationToken cancellationToken)
    {
        var userName = User.NormalizeUserName(request.UserName);
        var user = await db.Users.AsNoTracking()
            .Include(u => u.SocialLinks)
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);

        // видалений акаунт (зокрема в період відновлення) — для всіх як неіснуючий
        if (user is null || user.IsDeactivated)
        {
            throw new NotFoundException("Користувача не знайдено.");
        }

        var counts = new ProfileCountsDto(
            await db.Recipes.CountAsync(r => r.AuthorId == user.Id && r.Status == RecipeStatus.Published, cancellationToken),
            await db.Follows.CountAsync(
                f => f.FolloweeId == user.Id && db.Users.Any(u => u.Id == f.FollowerId && u.Status != UserStatus.Deactivated),
                cancellationToken),
            await db.Follows.CountAsync(
                f => f.FollowerId == user.Id && db.Users.Any(u => u.Id == f.FolloweeId && u.Status != UserStatus.Deactivated),
                cancellationToken));

        var isChef = user.HasRole(Role.Chef);
        var me = currentUser.UserId;
        var isFollowed = me is { } myId && myId != user.Id
            && await db.Follows.AnyAsync(f => f.FollowerId == myId && f.FolloweeId == user.Id, cancellationToken);

        return new PublicProfileDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            await avatars.GetAsync(user.AvatarId, cancellationToken),
            user.Bio,
            user.City,
            user.SocialLinks.OrderBy(l => l.Type).Select(l => new SocialLinkDto(l.Type, l.Url)).ToList(),
            isChef,
            isChef ? ChefProfileDto.From(await db.ChefProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken)) : null,
            user.CreatedAt,
            counts,
            me == user.Id,
            isFollowed);
    }
}
