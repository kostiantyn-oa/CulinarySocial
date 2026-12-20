using CulinarySocial.Application.Features.Studio.GetStudioRecipes;
using CulinarySocial.Domain.Recipes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

[ApiController]
[Route("api/studio")]
[Authorize]
public sealed class StudioController(ISender sender) : ControllerBase
{
    /// <summary>Мої рецепти: ?status=Draft|Published|Hidden (без status — усі) і лічильники для вкладок.</summary>
    [HttpGet("recipes")]
    [ProducesResponseType<StudioRecipesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudioRecipesDto>> GetRecipes(
        [FromQuery] RecipeStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetStudioRecipesQuery(status, page, pageSize), cancellationToken));
}
