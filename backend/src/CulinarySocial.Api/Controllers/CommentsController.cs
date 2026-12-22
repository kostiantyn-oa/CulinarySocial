using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Features.Comments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

/// <summary>Об'єкт обговорення — рівно одне з: recipeId, postId і menuSetId (етап 8). parentId — відповідь.</summary>
public sealed record CreateCommentRequest(Guid? RecipeId, Guid? PostId, Guid? MenuSetId, Guid? ParentId, string? Text);

public sealed record UpdateCommentRequest(string? Text);

/// <summary>Коментарі: читання — усі; зміни — автор коментаря (видалення — ще й модератор).</summary>
[ApiController]
[Route("api/comments")]
public sealed class CommentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CommentsPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentsPageDto>> Get(
        [FromQuery] Guid? recipeId, [FromQuery] Guid? postId, [FromQuery] Guid? menuSetId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetCommentsQuery(recipeId, postId, menuSetId, page, pageSize), cancellationToken));

    /// <summary>Потрібен підтверджений email (403). Відповідь на видалений коментар — 400.</summary>
    [HttpPost]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [ProducesResponseType<CommentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CommentDto>> Create(CreateCommentRequest body, CancellationToken cancellationToken)
    {
        var comment = await sender.Send(
            new CreateCommentCommand(body.RecipeId, body.PostId, body.MenuSetId, body.ParentId, body.Text ?? string.Empty), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, comment);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    [ProducesResponseType<CommentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CommentDto>> Update(Guid id, UpdateCommentRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateCommentCommand(id, body.Text ?? string.Empty), cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteCommentCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<CommentLikeStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CommentLikeStateDto>> Like(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new LikeCommentCommand(id), cancellationToken));

    [HttpDelete("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<CommentLikeStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CommentLikeStateDto>> Unlike(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UnlikeCommentCommand(id), cancellationToken));
}
