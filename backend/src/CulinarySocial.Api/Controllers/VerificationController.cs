using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Features.Verification;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

public sealed record VerificationBody(string? Text, IReadOnlyList<string>? Links, IReadOnlyList<Guid>? PhotoIds);

/// <summary>Заявка на верифікацію кухаря: підтверджений email і щонайменше 3 опубліковані рецепти.</summary>
[ApiController]
[Authorize]
[Route("api/verification")]
public sealed class VerificationController(ISender sender) : ControllerBase
{
    [HttpGet("eligibility")]
    [ProducesResponseType<EligibilityDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EligibilityDto>> GetEligibility(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetEligibilityQuery(), cancellationToken));

    /// <summary>Остання моя заявка; 204 — ще не подавав.</summary>
    [HttpGet]
    [ProducesResponseType<VerificationRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<VerificationRequestDto>> Get(CancellationToken cancellationToken)
        => await sender.Send(new GetMyVerificationQuery(), cancellationToken) is { } request ? Ok(request) : NoContent();

    /// <summary>409 — умови не виконано або заявка вже на розгляді.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [ProducesResponseType<VerificationRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VerificationRequestDto>> Submit(VerificationBody body, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await sender.Send(
            new SubmitVerificationCommand(body.Text ?? string.Empty, body.Links ?? [], body.PhotoIds ?? []), cancellationToken));
}
