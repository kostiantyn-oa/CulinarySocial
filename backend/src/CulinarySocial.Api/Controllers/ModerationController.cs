using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Verification;
using CulinarySocial.Domain.Chefs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record ReviewBody(string? Comment);

/// <summary>Панель модерації. Зараз — заявки на верифікацію; скарги, інгредієнти й журнал — етап 10.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Moderator)]
[Route("api/moderation")]
public sealed class ModerationController(ISender sender) : ControllerBase
{
    [HttpGet("verifications")]
    [ProducesResponseType<PagedResult<ModerationVerificationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ModerationVerificationDto>>> GetVerifications(
        [FromQuery] VerificationStatus status = VerificationStatus.Pending, [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetVerificationsQuery(status, page, pageSize), cancellationToken));

    [HttpPost("verifications/{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(Guid id, ReviewBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveVerificationCommand(id, body.Comment), cancellationToken);
        return NoContent();
    }

    [HttpPost("verifications/{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reject(Guid id, ReviewBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectVerificationCommand(id, body.Comment ?? string.Empty), cancellationToken);
        return NoContent();
    }
}
