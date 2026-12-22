using CulinarySocial.Application.Features.Search;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record LeftoversRequest(IReadOnlyList<Guid>? IngredientIds, bool HasBasics = true);

/// <summary>Пошук за залишками. Текстовий пошук рецептів — GET /api/recipes?q=.</summary>
[ApiController]
[Route("api/search")]
public sealed class SearchController(ISender sender) : ControllerBase
{
    /// <summary>Що приготувати з наявних продуктів — алгоритм без ШІ, доступний і гостям.</summary>
    [HttpPost("leftovers")]
    [ProducesResponseType<LeftoversResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LeftoversResultDto>> Leftovers(LeftoversRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SearchByLeftoversQuery(body.IngredientIds ?? [], body.HasBasics), cancellationToken));
}
