using CulinarySocial.Application.Features.Recipes.GetRecipes;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Recipes;

public sealed class GetRecipesQueryValidatorTests
{
    private readonly GetRecipesQueryValidator _validator = new();

    [Fact]
    public void Defaults_AreValid() => _validator.TestValidate(new GetRecipesQuery()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void FullFilter_IsValid()
        => _validator.TestValidate(new GetRecipesQuery
            {
                Q = "борщ",
                MaxMinutes = 60,
                MinRating = 4,
                Diet = [DietFilter.Vegan, DietFilter.GlutenFree],
                WithoutAllergens = ["milk"],
                Include = [Guid.CreateVersion7()],
                Sort = RecipeSort.Rating,
                Page = 2,
                PageSize = 48,
            })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void PageSizeTooLarge() => _validator.TestValidate(new GetRecipesQuery { PageSize = 100 }).ShouldHaveValidationErrorFor(x => x.PageSize);

    [Fact]
    public void PageZero() => _validator.TestValidate(new GetRecipesQuery { Page = 0 }).ShouldHaveValidationErrorFor(x => x.Page);

    [Fact]
    public void RatingAboveFive() => _validator.TestValidate(new GetRecipesQuery { MinRating = 6 }).ShouldHaveValidationErrorFor(x => x.MinRating);

    [Fact]
    public void TooManyIncludedIngredients()
        => _validator.TestValidate(new GetRecipesQuery { Include = Enumerable.Range(0, 11).Select(_ => Guid.CreateVersion7()).ToList() })
            .ShouldHaveValidationErrorFor(x => x.Include);
}
