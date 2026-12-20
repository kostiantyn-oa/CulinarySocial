using CulinarySocial.Application.Features.Recipes.Common;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Recipes;

public sealed class SaveRecipeRequestValidatorTests
{
    private readonly SaveRecipeRequestValidator _validator = new();
    private static readonly Guid Flour = Guid.CreateVersion7();
    private static readonly Guid Gram = Guid.CreateVersion7();

    private static SaveRecipeRequest Valid() => new()
    {
        Title = "Млинці",
        Servings = 4,
        IngredientGroups = [new IngredientGroupRequest(null, null, [new RecipeIngredientRequest(null, Flour, 200, Gram, null, false, true)])],
        Steps = [new StepRequest(null, "Змішати.", null, 300)],
    };

    [Fact]
    public void Valid_HasNoErrors() => _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void EmptyTitle() => _validator.TestValidate(Valid() with { Title = " " }).ShouldHaveValidationErrorFor(x => x.Title);

    [Fact]
    public void ServingsOutOfRange() => _validator.TestValidate(Valid() with { Servings = 0 }).ShouldHaveValidationErrorFor(x => x.Servings);

    [Fact]
    public void NonYouTubeVideo()
        => _validator.TestValidate(Valid() with { VideoUrl = "https://vimeo.com/1" }).ShouldHaveValidationErrorFor(x => x.VideoUrl);

    [Fact]
    public void AmountWithoutUnit_ErrorOnNestedField()
        => _validator.TestValidate(Valid() with
            {
                IngredientGroups = [new IngredientGroupRequest(null, null, [new RecipeIngredientRequest(null, Flour, 200, null, null, false, false)])],
            })
            .ShouldHaveValidationErrorFor("IngredientGroups[0].Ingredients[0].UnitId");

    [Fact]
    public void ToTaste_IsValid()
        => _validator.TestValidate(Valid() with
            {
                IngredientGroups = [new IngredientGroupRequest(null, null, [new RecipeIngredientRequest(null, Flour, null, null, "за смаком", false, false)])],
            })
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void EmptyStepText_ErrorOnNestedField()
        => _validator.TestValidate(Valid() with { Steps = [new StepRequest(null, "", null, null)] })
            .ShouldHaveValidationErrorFor("Steps[0].Text");

    [Fact]
    public void ZeroTimer()
        => _validator.TestValidate(Valid() with { Steps = [new StepRequest(null, "Варити", null, 0)] })
            .ShouldHaveValidationErrorFor("Steps[0].TimerSeconds");
}
