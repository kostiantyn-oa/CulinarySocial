using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Chefs;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Search;

public sealed record SuggestedRecipeDto(string Slug, string Title, MediaRefDto? Cover);

public sealed record SuggestResultDto(IReadOnlyList<SuggestedRecipeDto> Recipes, IReadOnlyList<AuthorSummaryDto> Authors);

/// <summary>GET /api/search/suggest?q= — підказки в шапці: кілька рецептів і авторів.</summary>
public sealed record SuggestQuery(string Q) : IRequest<SuggestResultDto>;

public sealed class SuggestQueryValidator : AbstractValidator<SuggestQuery>
{
    public SuggestQueryValidator() => RuleFor(x => x.Q).MaximumLength(100);
}

internal sealed class SuggestQueryHandler(IApplicationDbContext db, IRecipeTextSearch textSearch, RecipeCardLoader loader)
    : IRequestHandler<SuggestQuery, SuggestResultDto>
{
    private const int MinLength = 2;
    private const int RecipesLimit = 5;
    private const int AuthorsLimit = 4;

    public async Task<SuggestResultDto> Handle(SuggestQuery request, CancellationToken cancellationToken)
    {
        var text = request.Q.Trim();
        if (text.Length < MinLength)
        {
            return new SuggestResultDto([], []);
        }

        // «@olena» — шукають людину, а не страву
        var recipes = text.StartsWith('@')
            ? []
            : await textSearch.OrderByRelevance(textSearch.Filter(PublicRecipes.Query(db).AsNoTracking(), db.Ingredients, text), text)
                .ThenBy(r => r.Id)
                .Take(RecipesLimit)
                .Select(r => new { r.Slug, r.Title, r.CoverId })
                .ToListAsync(cancellationToken);
        var covers = await loader.LoadMediaAsync(recipes.Select(r => r.CoverId).OfType<Guid>().ToList(), cancellationToken);

        var authorIds = await AuthorSearch.Filter(db.Users.AsNoTracking(), text)
            .OrderByDescending(u => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.Role == Role.Chef))
            .ThenByDescending(u => db.Follows.Count(f => f.FolloweeId == u.Id))
            .ThenBy(u => u.Id)
            .Take(AuthorsLimit)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        var authors = await loader.LoadAuthorsAsync(authorIds, cancellationToken);

        return new SuggestResultDto(
            recipes.Select(r => new SuggestedRecipeDto(r.Slug, r.Title, r.CoverId is { } id ? covers.GetValueOrDefault(id) : null)).ToList(),
            authorIds.Where(authors.ContainsKey).Select(id => authors[id]).ToList());
    }
}
