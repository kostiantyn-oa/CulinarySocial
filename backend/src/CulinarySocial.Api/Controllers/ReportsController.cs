using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Domain.Moderation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

public sealed record AppealBody(string? Message);

/// <summary>Скарги користувачів і прохання авторів про повторну перевірку прихованого.</summary>
[ApiController]
[Authorize]
[Route("api")]
public sealed class ReportsController(ISender sender) : ControllerBase
{
    /// <summary>409 — скаргу на цей об'єкт уже надіслано.</summary>
    [HttpPost("reports")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateReportCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Чому мій запис приховано; 404 — не мій або не прихований.</summary>
    [HttpGet("appeals/{type}/{id:guid}")]
    public async Task<ActionResult<HiddenContentDto>> GetHidden(ModerationTargetType type, Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetHiddenContentQuery(type, id), cancellationToken));

    [HttpPost("appeals/{type}/{id:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [ProducesResponseType<HiddenContentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HiddenContentDto>> Appeal(ModerationTargetType type, Guid id, AppealBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SubmitAppealCommand(type, id, body.Message), cancellationToken));
}
