using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Features.Blog;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Studio.GetStudioRecipes;
using CulinarySocial.Application.Features.Studio.Stats;
using CulinarySocial.Domain.Common;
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

    /// <summary>Мої пости: ?status=Draft|Published|Hidden і лічильники для вкладок.</summary>
    [HttpGet("posts")]
    [ProducesResponseType<StudioPostsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudioPostsDto>> GetPosts(
        [FromQuery] ContentStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetStudioPostsQuery(status, page, pageSize), cancellationToken));

    /// <summary>Мої сети меню: ?status=Draft|Published|Hidden і лічильники для вкладок.</summary>
    [HttpGet("menus")]
    [ProducesResponseType<StudioMenusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudioMenusDto>> GetMenus(
        [FromQuery] ContentStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetStudioMenusQuery(status, page, pageSize), cancellationToken));

    /// <summary>Перегляди, лайки, збереження й підписники за 7, 30 або 90 днів — для графіків.</summary>
    [HttpGet("stats")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<StudioStatsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudioStatsDto>> GetStats([FromQuery] int days = 30, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetStudioStatsQuery(days), cancellationToken));

    /// <summary>Статистика одного мого рецепта.</summary>
    [HttpGet("stats/recipes/{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<RecipeStatsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeStatsDto>> GetRecipeStats(Guid id, [FromQuery] int days = 30, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetRecipeStatsQuery(id, days), cancellationToken));
}
