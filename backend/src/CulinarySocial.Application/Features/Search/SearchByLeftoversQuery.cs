using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Search;

/// <param name="Missing">Назви продуктів, яких бракує (порожньо — є все основне)</param>
public sealed record LeftoversRecipeDto(RecipeCardDto Recipe, int MatchedCount, int RequiredCount, IReadOnlyList<string> Missing);

/// <param name="HaveAll">«Є все основне»</param>
/// <param name="MissingFew">«Не вистачає 1–2 інгредієнтів»</param>
public sealed record LeftoversResultDto(IReadOnlyList<LeftoversRecipeDto> HaveAll, IReadOnlyList<LeftoversRecipeDto> MissingFew);

/// <summary>POST /api/search/leftovers — доступний і гостям, без ШІ.</summary>
/// <param name="HasBasics">«У мене є базові продукти» (сіль, олія, вода, цукор)</param>
public sealed record SearchByLeftoversQuery(IReadOnlyList<Guid> IngredientIds, bool HasBasics = true) : IRequest<LeftoversResultDto>;

public sealed class SearchByLeftoversQueryValidator : AbstractValidator<SearchByLeftoversQuery>
{
    public const int MaxIngredients = 30;

    public SearchByLeftoversQueryValidator()
        => RuleFor(x => x.IngredientIds)
            .Must(ids => ids.Count > 0).WithMessage("Додайте хоча б один продукт.")
            .Must(ids => ids.Count <= MaxIngredients).WithMessage($"Не більше {MaxIngredients} продуктів.");
}

/// <summary>
/// БД відбирає рецепти, де є хоча б один із продуктів (індекс за IngredientId), а чи підходить рецепт,
/// вирішує LeftoversMatcher у Domain — правила в одному місці й покриті unit-тестами.
/// </summary>
internal sealed class SearchByLeftoversQueryHandler(IApplicationDbContext db, RecipeCardLoader loader)
    : IRequestHandler<SearchByLeftoversQuery, LeftoversResultDto>
{
    private const int GroupLimit = 24;

    public async Task<LeftoversResultDto> Handle(SearchByLeftoversQuery request, CancellationToken cancellationToken)
    {
        var available = request.IngredientIds.ToHashSet();
        var availableIds = available.ToList();

        var candidates = PublicRecipes.Query(db).AsNoTracking()
            .Where(r => r.IngredientGroups.Any(g => g.Ingredients.Any(i => availableIds.Contains(i.IngredientId))));
        var recipes = await candidates
            .Select(r => new { r.Id, r.RatingAverage, r.LikesCount, r.PublishedAt })
            .ToListAsync(cancellationToken);
        var rows = await (
            from r in candidates
            from g in r.IngredientGroups
            from i in g.Ingredients
            select new { RecipeId = r.Id, i.IngredientId, i.IsMain, i.IsOptional }).ToListAsync(cancellationToken);

        var ingredientIds = rows.Select(r => r.IngredientId).Distinct().ToList();
        var ingredients = await db.Ingredients.AsNoTracking()
            .Where(i => ingredientIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Name, i.IsBasic })
            .ToDictionaryAsync(i => i.Id, cancellationToken);

        var rowsByRecipe = rows.ToLookup(r => r.RecipeId);
        var matches = recipes
            .Select(r => new
            {
                Recipe = r,
                Match = LeftoversMatcher.Match(
                    rowsByRecipe[r.Id].Select(i => new LeftoversIngredient(
                        i.IngredientId, i.IsMain, i.IsOptional, ingredients.GetValueOrDefault(i.IngredientId)?.IsBasic ?? false)),
                    available,
                    request.HasBasics),
            })
            .Where(x => x.Match is not null)
            // спершу ті, де бракує менше; далі — де використано більше залишків; далі — кращі
            .OrderBy(x => x.Match!.Missing.Count)
            .ThenByDescending(x => x.Match!.Matched)
            .ThenByDescending(x => x.Recipe.RatingAverage)
            .ThenByDescending(x => x.Recipe.LikesCount)
            .ThenByDescending(x => x.Recipe.PublishedAt)
            .ToList();

        var haveAll = matches.Where(x => x.Match!.Missing.Count == 0).Take(GroupLimit).ToList();
        var missingFew = matches.Where(x => x.Match!.Missing.Count > 0).Take(GroupLimit).ToList();
        var cards = (await loader.LoadAsync(haveAll.Concat(missingFew).Select(x => x.Recipe.Id).ToList(), cancellationToken))
            .ToDictionary(c => c.Id);

        LeftoversRecipeDto Map(Guid recipeId, LeftoversMatch match) => new(
            cards[recipeId],
            match.Matched,
            match.Required,
            match.Missing.Select(id => ingredients.GetValueOrDefault(id)?.Name).OfType<string>().ToList());

        return new LeftoversResultDto(
            haveAll.Where(x => cards.ContainsKey(x.Recipe.Id)).Select(x => Map(x.Recipe.Id, x.Match!)).ToList(),
            missingFew.Where(x => cards.ContainsKey(x.Recipe.Id)).Select(x => Map(x.Recipe.Id, x.Match!)).ToList());
    }
}
