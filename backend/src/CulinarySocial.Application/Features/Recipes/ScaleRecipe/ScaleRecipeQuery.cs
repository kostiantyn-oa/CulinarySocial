using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.ScaleRecipe;

/// <param name="ExactAmount">Для штук: точне значення до округлення («2 шт. (точно 1,5)»)</param>
public sealed record ScaledIngredientDto(Guid Id, decimal? Amount, UnitRefDto? Unit, decimal? ExactAmount);

public sealed record RecipeScaleDto(int BaseServings, int Servings, IReadOnlyList<ScaledIngredientDto> Ingredients);

/// <summary>
/// Перерахунок кількостей на N порцій. Логіка — у Domain (QuantityScaler, покрито unit-тестами):
/// одне джерело правди для сторінки рецепта, а згодом і для сетів меню та списку покупок.
/// </summary>
public sealed record ScaleRecipeQuery(Guid Id, int Servings) : IRequest<RecipeScaleDto>;

public sealed class ScaleRecipeQueryValidator : AbstractValidator<ScaleRecipeQuery>
{
    public ScaleRecipeQueryValidator()
        => RuleFor(x => x.Servings).InclusiveBetween(RecipeConstraints.MinServings, RecipeConstraints.MaxServings);
}

internal sealed class ScaleRecipeQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ScaleRecipeQuery, RecipeScaleDto>
{
    public async Task<RecipeScaleDto> Handle(ScaleRecipeQuery request, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes.AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (recipe is null || !RecipeAccess.CanView(recipe.Status, recipe.AuthorId, currentUser))
        {
            throw new NotFoundException("Рецепт не знайдено.");
        }

        var units = await db.Units.AsNoTracking().ToListAsync(cancellationToken);
        var unitsById = units.ToDictionary(u => u.Id);
        var factor = QuantityScaler.Factor(recipe.Servings, request.Servings);

        var scaled = recipe.IngredientGroups.OrderBy(g => g.Order)
            .SelectMany(g => g.Ingredients.OrderBy(i => i.Order))
            .Select(i =>
            {
                var unit = i.UnitId is { } unitId ? unitsById.GetValueOrDefault(unitId) : null;
                var result = QuantityScaler.Scale(i.Amount, unit, factor, units);
                var resultUnit = result.UnitId is { } resultUnitId ? unitsById.GetValueOrDefault(resultUnitId) : null;
                return new ScaledIngredientDto(
                    i.Id,
                    result.Amount.Trim(),
                    resultUnit is null ? null : new UnitRefDto(resultUnit.Id, resultUnit.Name, resultUnit.Abbreviation),
                    result.ExactAmount.Trim());
            })
            .ToList();

        return new RecipeScaleDto(recipe.Servings, request.Servings, scaled);
    }
}
