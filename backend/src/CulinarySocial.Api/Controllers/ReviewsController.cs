using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Reviews;
using CulinarySocial.Api.Startup;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

/// <summary>Тіло створення/редагування відгуку: оцінка, текст, до 5 фото (id з /api/media) і, за бажання, «Моя версія», за якою готували.</summary>
public sealed record ReviewRequest(int Rating, string? Text, IReadOnlyList<Guid>? PhotoIds, Guid? AdaptationId = null);

public sealed record ReviewReplyRequest(string? Text);

public sealed record AuthorsChoiceRequest(bool IsAuthorsChoice);

/// <summary>Відгуки з фото. Відповідь і «Вибір автора» — лише автор рецепта.</summary>
[ApiController]
[Route("api")]
public sealed class ReviewsController(ISender sender) : ControllerBase
{
    /// <summary>Підсумок (середня, розподіл), мій відгук і сторінка списку. rating — фільтр за зірками.</summary>
    [HttpGet("recipes/{recipeId:guid}/reviews")]
    [ProducesResponseType<RecipeReviewsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeReviewsDto>> GetForRecipe(
        Guid recipeId, [FromQuery] int? rating, [FromQuery] bool withPhotos = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetRecipeReviewsQuery(recipeId, rating, withPhotos, page, pageSize), cancellationToken));

    /// <summary>Галерея «Як це вийшло в інших».</summary>
    [HttpGet("recipes/{recipeId:guid}/reviews/photos")]
    [ProducesResponseType<PagedResult<ReviewPhotoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReviewPhotoDto>>> GetPhotos(
        Guid recipeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 24, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetReviewPhotosQuery(recipeId, page, pageSize), cancellationToken));

    /// <summary>Залишити відгук: потрібен підтверджений email; власний рецепт оцінити не можна; один відгук на рецепт (409).</summary>
    [HttpPost("recipes/{recipeId:guid}/reviews")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDto>> Create(Guid recipeId, ReviewRequest body, CancellationToken cancellationToken)
    {
        var review = await sender.Send(
            new CreateReviewCommand(recipeId, body.Rating, body.Text ?? string.Empty, body.PhotoIds ?? [], body.AdaptationId), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, review);
    }

    [HttpPut("reviews/{id:guid}")]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReviewDto>> Update(Guid id, ReviewRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateReviewCommand(id, body.Rating, body.Text ?? string.Empty, body.PhotoIds ?? [], body.AdaptationId), cancellationToken));

    /// <summary>Видалити: автор відгуку або модератор.</summary>
    [HttpDelete("reviews/{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteReviewCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPut("reviews/{id:guid}/reply")]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReviewDto>> Reply(Guid id, ReviewReplyRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ReplyToReviewCommand(id, body.Text ?? string.Empty), cancellationToken));

    [HttpPut("reviews/{id:guid}/authors-choice")]
    [Authorize]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReviewDto>> SetAuthorsChoice(Guid id, AuthorsChoiceRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetAuthorsChoiceCommand(id, body.IsAuthorsChoice), cancellationToken));
}
