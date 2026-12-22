using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Feed;
using CulinarySocial.Application.Features.Recipes.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <summary>Головна сторінка і стрічка.</summary>
[ApiController]
[Route("api")]
public sealed class FeedController(ISender sender) : ControllerBase
{
    /// <summary>Усі блоки головної; для авторизованих — ще й «Нове від ваших підписок».</summary>
    [HttpGet("home")]
    [ProducesResponseType<HomeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HomeDto>> GetHome(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetHomeQuery(), cancellationToken));

    /// <summary>Нове від авторів, на яких я підписаний (новіші першими).</summary>
    [HttpGet("feed/following")]
    [Authorize]
    [ProducesResponseType<PagedResult<FeedItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<FeedItemDto>>> GetFollowing(
        [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetFollowingFeedQuery(page, pageSize), cancellationToken));

    /// <summary>Популярне за 7 днів: лайки + збереження × 2 + відгуки з фото × 3.</summary>
    [HttpGet("feed/popular")]
    [ProducesResponseType<PagedResult<RecipeCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RecipeCardDto>>> GetPopular(
        [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetPopularFeedQuery(page, pageSize), cancellationToken));
}
