using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Studio.GetStudioRecipes;

public sealed record StudioStatusCountsDto(int All, int Draft, int Published, int Hidden);

/// <param name="Counts">Для лічильників на вкладках «Усі / Чернетки / Опубліковані / Приховані»</param>
public sealed record StudioRecipesDto(PagedResult<RecipeCardDto> Recipes, StudioStatusCountsDto Counts);

/// <summary>Студія → «Мої рецепти»: власні рецепти всіх статусів, останні змінені — першими.</summary>
public sealed record GetStudioRecipesQuery(RecipeStatus? Status, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<StudioRecipesDto>;

public sealed class GetStudioRecipesQueryValidator : AbstractValidator<GetStudioRecipesQuery>
{
    public GetStudioRecipesQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetStudioRecipesQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetStudioRecipesQuery, StudioRecipesDto>
{
    public async Task<StudioRecipesDto> Handle(GetStudioRecipesQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var mine = db.Recipes.AsNoTracking().Where(r => r.AuthorId == userId);

        var counts = await mine
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var filtered = request.Status is { } status ? mine.Where(r => r.Status == status) : mine;
        var total = request.Status is { } s ? counts.GetValueOrDefault(s) : counts.Values.Sum();

        var ids = await filtered
            .OrderByDescending(r => r.UpdatedAt)
            .ThenBy(r => r.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var items = await loader.LoadAsync(ids, cancellationToken);

        return new StudioRecipesDto(
            new PagedResult<RecipeCardDto>(items, request.Page, request.PageSize, total),
            new StudioStatusCountsDto(
                counts.Values.Sum(),
                counts.GetValueOrDefault(RecipeStatus.Draft),
                counts.GetValueOrDefault(RecipeStatus.Published),
                counts.GetValueOrDefault(RecipeStatus.Hidden)));
    }
}
