using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Collections;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <summary>Створення й редагування: назва, опис, власна обкладинка (id з /api/media), приватність.</summary>
public sealed record CollectionRequest(string? Name, string? Description, Guid? CoverId, bool IsPublic);

/// <summary>Колекції рецептів. Публічні видно всім, приватні — лише власнику.</summary>
[ApiController]
[Route("api")]
public sealed class CollectionsController(ISender sender) : ControllerBase
{
    /// <summary>Мої колекції; з recipeId — ще й позначка, де цей рецепт уже є.</summary>
    [HttpGet("me/collections")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<CollectionSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CollectionSummaryDto>>> GetMine([FromQuery] Guid? recipeId, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMyCollectionsQuery(recipeId), cancellationToken));

    [HttpGet("collections/{id:guid}")]
    [ProducesResponseType<CollectionDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CollectionDetailDto>> Get(
        Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetCollectionQuery(id, page, pageSize), cancellationToken));

    [HttpPost("collections")]
    [Authorize]
    [ProducesResponseType<CollectionSummaryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CollectionSummaryDto>> Create(CollectionRequest body, CancellationToken cancellationToken)
    {
        var collection = await sender.Send(
            new CreateCollectionCommand(body.Name ?? string.Empty, body.Description, body.CoverId, body.IsPublic), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = collection.Id }, collection);
    }

    /// <summary>«Збережене» не можна перейменувати (400).</summary>
    [HttpPut("collections/{id:guid}")]
    [Authorize]
    [ProducesResponseType<CollectionSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollectionSummaryDto>> Update(Guid id, CollectionRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(
            new UpdateCollectionCommand(id, body.Name ?? string.Empty, body.Description, body.CoverId, body.IsPublic), cancellationToken));

    /// <summary>«Збережене» не можна видалити (400).</summary>
    [HttpDelete("collections/{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteCollectionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("collections/{id:guid}/recipes/{recipeId:guid}")]
    [Authorize]
    [ProducesResponseType<SaveStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaveStateDto>> AddRecipe(Guid id, Guid recipeId, CancellationToken cancellationToken)
        => Ok(await sender.Send(new AddRecipeToCollectionCommand(id, recipeId), cancellationToken));

    [HttpDelete("collections/{id:guid}/recipes/{recipeId:guid}")]
    [Authorize]
    [ProducesResponseType<SaveStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SaveStateDto>> RemoveRecipe(Guid id, Guid recipeId, CancellationToken cancellationToken)
        => Ok(await sender.Send(new RemoveRecipeFromCollectionCommand(id, recipeId), cancellationToken));
}
