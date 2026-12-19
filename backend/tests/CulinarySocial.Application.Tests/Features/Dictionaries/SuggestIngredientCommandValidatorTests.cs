using CulinarySocial.Application.Features.Dictionaries.SuggestIngredient;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Dictionaries;

public sealed class SuggestIngredientCommandValidatorTests
{
    private readonly SuggestIngredientCommandValidator _validator = new();

    [Theory]
    [InlineData("Юзу")]
    [InlineData("Перець халапеньйо")]
    public void Valid(string name) => _validator.TestValidate(new SuggestIngredientCommand(name)).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("я")]
    [InlineData("123")]
    public void Invalid(string name)
        => _validator.TestValidate(new SuggestIngredientCommand(name)).ShouldHaveValidationErrorFor(x => x.Name);

    [Fact]
    public void TooLong()
        => _validator.TestValidate(new SuggestIngredientCommand(new string('а', 101))).ShouldHaveValidationErrorFor(x => x.Name);
}
