using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Collections;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipes;
using CulinarySocial.Application.Features.Reviews;
using CulinarySocial.Application.Features.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <summary>Публічні профілі, підписки, відгуки й колекції. Вкладки блогу й сетів меню — етап 8.</summary>
[ApiController]
[Route("api/users")]
public sealed class UsersController(ISender sender) : ControllerBase
{
    [HttpGet("{username}")]
    [ProducesResponseType<PublicProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicProfileDto>> GetProfile(string username, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetPublicProfileQuery(username), cancellationToken));

    /// <summary>Опубліковані рецепти автора (той самий запит, що й каталог з фільтром author).</summary>
    [HttpGet("{username}/recipes")]
    public async Task<ActionResult<PagedResult<RecipeCardDto>>> GetRecipes(
        string username, [FromQuery] RecipeSort? sort, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(
            new GetRecipesQuery { Author = username, Sort = sort ?? RecipeSort.Newest, Page = page, PageSize = pageSize },
            cancellationToken));

    /// <summary>Вкладка «Відгуки»: відгуки користувача на опубліковані рецепти.</summary>
    [HttpGet("{username}/reviews")]
    public async Task<ActionResult<PagedResult<UserReviewDto>>> GetReviews(
        string username, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetUserReviewsQuery(username, page, pageSize), cancellationToken));

    /// <summary>Вкладка «Колекції»: лише публічні.</summary>
    [HttpGet("{username}/collections")]
    public async Task<ActionResult<IReadOnlyList<CollectionSummaryDto>>> GetCollections(string username, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetUserCollectionsQuery(username), cancellationToken));

    [HttpGet("{username}/followers")]
    public async Task<ActionResult<PagedResult<FollowListItemDto>>> GetFollowers(
        string username, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetFollowListQuery(username, FollowDirection.Followers, page, pageSize), cancellationToken));

    [HttpGet("{username}/following")]
    public async Task<ActionResult<PagedResult<FollowListItemDto>>> GetFollowing(
        string username, [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetFollowListQuery(username, FollowDirection.Following, page, pageSize), cancellationToken));

    [HttpPost("{id:guid}/follow")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Follow(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new FollowUserCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/follow")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unfollow(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnfollowUserCommand(id), cancellationToken);
        return NoContent();
    }
}
