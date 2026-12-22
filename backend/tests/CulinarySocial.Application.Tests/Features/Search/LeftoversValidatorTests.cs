using CulinarySocial.Application.Features.Search;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Search;

public sealed class LeftoversValidatorTests
{
    [Fact]
    public void Empty()
        => new SearchByLeftoversQueryValidator().TestValidate(new SearchByLeftoversQuery([])).ShouldHaveValidationErrorFor(x => x.IngredientIds);

    [Fact]
    public void TooMany()
        => new SearchByLeftoversQueryValidator()
            .TestValidate(new SearchByLeftoversQuery(Enumerable.Range(0, 31).Select(_ => Guid.CreateVersion7()).ToList()))
            .ShouldHaveValidationErrorFor(x => x.IngredientIds);
}
