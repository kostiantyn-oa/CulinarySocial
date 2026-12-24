using CulinarySocial.Application.Features.ShoppingList;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <param name="ExcludedItemIds">Id рядків рецепта з галочкою «вже є»</param>
public sealed record AddRecipeToShoppingListRequest(Guid RecipeId, int Servings, IReadOnlyList<Guid>? ExcludedItemIds);

public sealed record AddMenuToShoppingListRequest(Guid MenuSetId, int Guests);

public sealed record AddShoppingListItemRequest(string? Text);

public sealed record CheckShoppingListItemRequest(bool IsChecked);

/// <summary>Мій список покупок.</summary>
[ApiController]
[Authorize]
[Route("api/me/shopping-list")]
public sealed class ShoppingListController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ShoppingListDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ShoppingListDto>> Get(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetShoppingListQuery(), cancellationToken));

    /// <summary>Інгредієнти рецепта на N порцій: однакові сумуються з тими, що вже у списку.</summary>
    [HttpPost("from-recipe")]
    [ProducesResponseType<AddRecipeToShoppingListResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddRecipeToShoppingListResult>> AddRecipe(AddRecipeToShoppingListRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(
            new AddRecipeToShoppingListCommand(body.RecipeId, body.Servings, body.ExcludedItemIds ?? []), cancellationToken));

    /// <summary>Продукти на весь сет меню: кожна страва — по порції на гостя.</summary>
    [HttpPost("from-menu")]
    [ProducesResponseType<AddMenuToShoppingListResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddMenuToShoppingListResult>> AddMenu(AddMenuToShoppingListRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new AddMenuToShoppingListCommand(body.MenuSetId, body.Guests), cancellationToken));

    [HttpPost("items")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddItem(AddShoppingListItemRequest body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, new { id = await sender.Send(new AddShoppingListItemCommand(body.Text ?? string.Empty), cancellationToken) });

    [HttpPatch("items/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Check(Guid id, CheckShoppingListItemRequest body, CancellationToken cancellationToken)
    {
        await sender.Send(new CheckShoppingListItemCommand(id, body.IsChecked), cancellationToken);
        return NoContent();
    }

    [HttpDelete("items/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveShoppingListItemCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>«Очистити куплене».</summary>
    [HttpDelete("checked")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearChecked(CancellationToken cancellationToken)
    {
        await sender.Send(new ClearCheckedItemsCommand(), cancellationToken);
        return NoContent();
    }
}
