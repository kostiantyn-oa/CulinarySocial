using CulinarySocial.Application.Features.Adaptations;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Adaptations;

public sealed class AdaptationValidatorsTests
{
    private static CreateAdaptationCommand Create(string title = "без глютену", int servings = 4, string? notes = null)
        => new(Guid.CreateVersion7(), title, servings, notes, []);

    [Fact]
    public void Create_Valid() => new CreateAdaptationCommandValidator().TestValidate(Create()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Create_EmptyTitle() => new CreateAdaptationCommandValidator().TestValidate(Create(" ")).ShouldHaveValidationErrorFor(x => x.Title);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Create_ServingsOutOfRange(int servings)
        => new CreateAdaptationCommandValidator().TestValidate(Create(servings: servings)).ShouldHaveValidationErrorFor(x => x.Servings);

    [Fact]
    public void Update_LongNotes()
        => new UpdateAdaptationCommandValidator()
            .TestValidate(new UpdateAdaptationCommand(Guid.CreateVersion7(), "без глютену", 4, new string('а', 2001), [], false))
            .ShouldHaveValidationErrorFor(x => x.Notes);
}
