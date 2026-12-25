using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Admin;

public enum AdminUserFilter
{
    All,
    Chefs,
    Moderators,
    Admins,
    Blocked,
    /// <summary>Видалили акаунт</summary>
    Deactivated,
}

/// <param name="Roles">Без базової User: її мають усі</param>
/// <param name="BlockedUntil">null для заблокованого — безстроково</param>
public sealed record AdminUserDto(
    AuthorSummaryDto User, string Email, bool EmailConfirmed, IReadOnlyList<Role> Roles, bool IsBlocked, DateTimeOffset? BlockedUntil,
    bool IsDeactivated, DateTimeOffset CreatedAt, int RecipesCount, bool IsMe);

/// <summary>GET /api/admin/users?q=&amp;filter=&amp;page= — пошук за ім'ям, @username або email; нові першими.</summary>
public sealed record GetAdminUsersQuery(string? Q = null, AdminUserFilter Filter = AdminUserFilter.All, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<AdminUserDto>>;

public sealed class GetAdminUsersQueryValidator : AbstractValidator<GetAdminUsersQuery>
{
    public GetAdminUsersQueryValidator()
    {
        RuleFor(x => x.Filter).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>PUT /api/admin/users/{id}/roles — повний перелік ролей; базова User лишається завжди.</summary>
public sealed record UpdateUserRolesCommand(Guid Id, IReadOnlyList<Role> Roles) : IRequest<AdminUserDto>;

public sealed class UpdateUserRolesCommandValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
        => RuleFor(x => x.Roles).Must(r => r is not null && r.All(Enum.IsDefined)).WithMessage("Невідома роль.");
}

internal sealed class AdminUsersHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader, Moderator moderator, IAccessTokenRevoker tokenRevoker, TimeProvider timeProvider)
    : IRequestHandler<GetAdminUsersQuery, PagedResult<AdminUserDto>>, IRequestHandler<UpdateUserRolesCommand, AdminUserDto>
{
    public async Task<PagedResult<AdminUserDto>> Handle(GetAdminUsersQuery request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var query = db.Users.AsNoTracking();
        var q = request.Q?.Trim().TrimStart('@').ToLowerInvariant();
        if (!string.IsNullOrEmpty(q))
        {
            query = query.Where(u => u.DisplayName.ToLower().Contains(q) || u.UserName.Contains(q) || u.Email.Contains(q));
        }
        query = request.Filter switch
        {
            AdminUserFilter.Chefs => WithRole(Role.Chef),
            AdminUserFilter.Moderators => WithRole(Role.Moderator),
            AdminUserFilter.Admins => WithRole(Role.Admin),
            AdminUserFilter.Blocked => query.Where(u => u.Status == UserStatus.Blocked && (u.BlockedUntil == null || u.BlockedUntil > now)),
            AdminUserFilter.Deactivated => query.Where(u => u.Status == UserStatus.Deactivated),
            _ => query,
        };

        var total = await query.CountAsync(cancellationToken);
        var ids = await query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(u => u.Id).ToListAsync(cancellationToken);
        return new PagedResult<AdminUserDto>(await LoadAsync(ids, now, cancellationToken), request.Page, request.PageSize, total);

        IQueryable<User> WithRole(Role role) => query.Where(u => db.UserRoles.Any(r => r.UserId == u.Id && r.Role == role));
    }

    public async Task<AdminUserDto> Handle(UpdateUserRolesCommand request, CancellationToken cancellationToken)
    {
        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Користувача не знайдено.");
        var wasAdmin = user.HasRole(Role.Admin);
        var (added, removed) = user.SetRoles(request.Roles);
        var now = timeProvider.GetUtcNow();
        if (added.Count + removed.Count == 0)
        {
            return (await LoadAsync([user.Id], now, cancellationToken))[0];
        }

        if (wasAdmin && removed.Contains(Role.Admin) && !await db.UserRoles.AnyAsync(
                r => r.Role == Role.Admin && r.UserId != user.Id && db.Users.Any(u => u.Id == r.UserId && u.Status == UserStatus.Active), cancellationToken))
        {
            throw new ConflictException("Це останній адміністратор: спершу призначте іншого.");
        }
        if (added.Contains(Role.Chef) && !await db.ChefProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
        {
            db.ChefProfiles.Add(new ChefProfile(user.Id, now)); // як і після схваленої заявки на верифікацію
        }

        moderator.Log(user, ModerationActionType.RolesChanged, Describe(added, removed));
        await db.SaveChangesAsync(cancellationToken);

        // Ролі записані в access-токені, тож старий має згаснути зараз, а не за 15 хвилин. Сесія лишається:
        // refresh-токен чинний, і браузер непомітно отримає новий токен уже з новими ролями
        tokenRevoker.RevokeAll(user.Id);
        return (await LoadAsync([user.Id], now, cancellationToken))[0];
    }

    internal static string Describe(IReadOnlyCollection<Role> added, IReadOnlyCollection<Role> removed)
    {
        var parts = new[] { ("Надано", added), ("Знято", removed) }
            .Where(p => p.Item2.Count > 0)
            .Select(p => $"{p.Item1}: {string.Join(", ", p.Item2.Select(Name))}");
        return string.Join(". ", parts);

        static string Name(Role role) => role switch
        {
            Role.Chef => "кухар",
            Role.Moderator => "модератор",
            Role.Admin => "адміністратор",
            _ => role.ToString(),
        };
    }

    private async Task<List<AdminUserDto>> LoadAsync(List<Guid> ids, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rows = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new
            {
                u.Id, u.Email, u.EmailConfirmed, u.Status, u.BlockedUntil, u.CreatedAt,
                Recipes = db.Recipes.Count(r => r.AuthorId == u.Id && r.Status == RecipeStatus.Published),
            })
            .ToDictionaryAsync(u => u.Id, cancellationToken);
        var roles = (await db.UserRoles.AsNoTracking().Where(r => ids.Contains(r.UserId) && r.Role != Role.User).ToListAsync(cancellationToken))
            .ToLookup(r => r.UserId, r => r.Role);
        var people = await loader.LoadAuthorsAsync(ids, cancellationToken);

        return ids.Where(rows.ContainsKey).Select(id =>
        {
            var u = rows[id];
            var isBlocked = u.Status == UserStatus.Blocked && (u.BlockedUntil is null || u.BlockedUntil > now);
            return new AdminUserDto(
                people[id], u.Email, u.EmailConfirmed, roles[id].Order().ToList(), isBlocked, isBlocked ? u.BlockedUntil : null,
                u.Status == UserStatus.Deactivated, u.CreatedAt, u.Recipes, id == currentUser.UserId);
        }).ToList();
    }
}
