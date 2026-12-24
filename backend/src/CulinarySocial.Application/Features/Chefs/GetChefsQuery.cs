using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Chefs;

/// <summary>Кухарські поля профілю.</summary>
public sealed record ChefProfileDto(IReadOnlyList<ChefSpecialization> Specializations, string? Experience, string? Workplace)
{
    public static readonly ChefProfileDto Empty = new([], null, null);

    public static ChefProfileDto From(ChefProfile? profile)
        => profile is null
            ? Empty
            : new ChefProfileDto(profile.Specializations.Select(Enum.Parse<ChefSpecialization>).ToList(), profile.Experience, profile.Workplace);
}

public sealed record ChefCardDto(
    AuthorSummaryDto Author, string? City, string? Bio, IReadOnlyList<ChefSpecialization> Specializations,
    int RecipesCount, int FollowersCount, bool IsFollowedByMe);

/// <summary>GET /api/chefs?q=&amp;specialization= — верифіковані кухарі; популярніші (за підписниками) першими.</summary>
public sealed record GetChefsQuery(string? Q, ChefSpecialization? Specialization, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<ChefCardDto>>;

public sealed class GetChefsQueryValidator : AbstractValidator<GetChefsQuery>
{
    public GetChefsQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(100);
        RuleFor(x => x.Specialization).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetChefsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetChefsQuery, PagedResult<ChefCardDto>>
{
    public async Task<PagedResult<ChefCardDto>> Handle(GetChefsQuery request, CancellationToken cancellationToken)
    {
        var query = AuthorSearch.Filter(db.Users.AsNoTracking(), request.Q)
            .Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.Role == Role.Chef));
        if (request.Specialization is { } specialization)
        {
            var name = specialization.ToString();
            query = query.Where(u => db.ChefProfiles.Any(p => p.UserId == u.Id && p.Specializations.Contains(name)));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .Select(u => new
            {
                u.Id, u.City, u.Bio, u.DisplayName,
                Recipes = db.Recipes.Count(r => r.AuthorId == u.Id && r.Status == RecipeStatus.Published),
                Followers = db.Follows.Count(f => f.FolloweeId == u.Id && db.Users.Any(x => x.Id == f.FollowerId && x.Status != UserStatus.Deactivated)),
            })
            .OrderByDescending(x => x.Followers)
            .ThenBy(x => x.DisplayName)
            .ThenBy(x => x.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var ids = rows.Select(r => r.Id).ToList();
        var authors = await loader.LoadAuthorsAsync(ids, cancellationToken);
        var profiles = await db.ChefProfiles.AsNoTracking().Where(p => ids.Contains(p.UserId)).ToDictionaryAsync(p => p.UserId, cancellationToken);
        var followed = currentUser.UserId is { } me
            ? (await db.Follows.Where(f => f.FollowerId == me && ids.Contains(f.FolloweeId)).Select(f => f.FolloweeId).ToListAsync(cancellationToken)).ToHashSet()
            : [];

        var items = rows.Where(r => authors.ContainsKey(r.Id)).Select(r => new ChefCardDto(
            authors[r.Id], r.City, r.Bio, ChefProfileDto.From(profiles.GetValueOrDefault(r.Id)).Specializations,
            r.Recipes, r.Followers, followed.Contains(r.Id))).ToList();
        return new PagedResult<ChefCardDto>(items, request.Page, request.PageSize, total);
    }
}

/// <summary>Пошук авторів за ім'ям або @username (специфікація: «Окремо — пошук авторів»).</summary>
internal static class AuthorSearch
{
    public static IQueryable<User> Filter(IQueryable<User> users, string? text)
    {
        users = users.Where(u => u.Status != UserStatus.Deactivated);
        var q = text?.Trim().TrimStart('@').ToLowerInvariant();
        return string.IsNullOrEmpty(q) ? users : users.Where(u => u.DisplayName.ToLower().Contains(q) || u.UserName.Contains(q));
    }
}
