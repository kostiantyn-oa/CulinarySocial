using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Users;

// ---------- Підписатися / відписатися ----------

/// <summary>POST /api/users/{id}/follow — ідемпотентно: повторна підписка нічого не змінює.</summary>
public sealed record FollowUserCommand(Guid UserId) : IRequest;

internal sealed class FollowUserCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider, Notifier notifier)
    : IRequestHandler<FollowUserCommand>
{
    public async Task Handle(FollowUserCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();

        if (!await db.Users.AnyAsync(u => u.Id == request.UserId && u.Status != UserStatus.Deactivated, cancellationToken))
        {
            throw new NotFoundException("Користувача не знайдено.");
        }
        if (await db.Follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == request.UserId, cancellationToken))
        {
            return;
        }

        db.Follows.Add(Follow.Create(me, request.UserId, timeProvider.GetUtcNow())); // на себе — DomainException
        await notifier.FollowedAsync(me, request.UserId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record UnfollowUserCommand(Guid UserId) : IRequest;

internal sealed class UnfollowUserCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, Notifier notifier)
    : IRequestHandler<UnfollowUserCommand>
{
    public async Task Handle(UnfollowUserCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var follow = await db.Follows.FirstOrDefaultAsync(f => f.FollowerId == me && f.FolloweeId == request.UserId, cancellationToken);
        if (follow is not null)
        {
            db.Follows.Remove(follow);
            await notifier.UnfollowedAsync(me, request.UserId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}

// ---------- Списки підписників і підписок ----------

public sealed record FollowListItemDto(
    Guid Id,
    string UserName,
    string DisplayName,
    string? AvatarUrl,
    bool IsVerified,
    bool IsFollowedByMe);

public enum FollowDirection
{
    /// <summary>Хто підписаний на користувача</summary>
    Followers,
    /// <summary>На кого підписаний користувач</summary>
    Following,
}

/// <summary>Списки публічні (специфікація); нові підписки — першими.</summary>
public sealed record GetFollowListQuery(string UserName, FollowDirection Direction, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<FollowListItemDto>>;

public sealed class GetFollowListQueryValidator : AbstractValidator<GetFollowListQuery>
{
    public GetFollowListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetFollowListQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetFollowListQuery, PagedResult<FollowListItemDto>>
{
    public async Task<PagedResult<FollowListItemDto>> Handle(GetFollowListQuery request, CancellationToken cancellationToken)
    {
        var userName = User.NormalizeUserName(request.UserName);
        var userId = await db.Users
            .Where(u => u.UserName == userName && u.Status != UserStatus.Deactivated)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Користувача не знайдено.");

        // Проєкція «інша сторона підписки» + час, щоб сортувати новіші першими
        var people = request.Direction == FollowDirection.Followers
            ? db.Follows.Where(f => f.FolloweeId == userId).Select(f => new { PersonId = f.FollowerId, f.CreatedAt })
            : db.Follows.Where(f => f.FollowerId == userId).Select(f => new { PersonId = f.FolloweeId, f.CreatedAt });
        people = people.Where(p => db.Users.Any(u => u.Id == p.PersonId && u.Status != UserStatus.Deactivated));

        var total = await people.CountAsync(cancellationToken);
        var ids = await people
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.PersonId)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .Select(p => p.PersonId)
            .ToListAsync(cancellationToken);

        var authors = await loader.LoadAuthorsAsync(ids, cancellationToken);
        var followedByMe = currentUser.UserId is { } me
            ? (await db.Follows.Where(f => f.FollowerId == me && ids.Contains(f.FolloweeId)).Select(f => f.FolloweeId).ToListAsync(cancellationToken)).ToHashSet()
            : [];

        var items = ids.Where(authors.ContainsKey).Select(id => authors[id]).Select(a => new FollowListItemDto(
            a.Id, a.UserName, a.DisplayName, a.AvatarUrl, a.IsVerified, followedByMe.Contains(a.Id))).ToList();

        return new PagedResult<FollowListItemDto>(items, request.Page, request.PageSize, total);
    }
}
