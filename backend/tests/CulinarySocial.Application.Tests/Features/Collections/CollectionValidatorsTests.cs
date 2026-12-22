using CulinarySocial.Application.Features.Collections;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Collections;

public sealed class CollectionValidatorsTests
{
    [Fact]
    public void Create_Valid()
        => new CreateCollectionCommandValidator().TestValidate(new CreateCollectionCommand("На свята", null, null, false))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Create_EmptyName()
        => new CreateCollectionCommandValidator().TestValidate(new CreateCollectionCommand(" ", null, null, false))
            .ShouldHaveValidationErrorFor(x => x.Name);

    [Fact]
    public void Update_TooLongDescription()
        => new UpdateCollectionCommandValidator()
            .TestValidate(new UpdateCollectionCommand(Guid.CreateVersion7(), "Назва", new string('а', 501), null, false))
            .ShouldHaveValidationErrorFor(x => x.Description);
}
