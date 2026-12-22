using CulinarySocial.Application.Features.ShoppingList;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.ShoppingList;

public sealed class ShoppingListValidatorsTests
{
    [Fact]
    public void Item_Empty()
        => new AddShoppingListItemCommandValidator().TestValidate(new AddShoppingListItemCommand(" ")).ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void Recipe_ZeroServings()
        => new AddRecipeToShoppingListCommandValidator()
            .TestValidate(new AddRecipeToShoppingListCommand(Guid.CreateVersion7(), 0, []))
            .ShouldHaveValidationErrorFor(x => x.Servings);
}
