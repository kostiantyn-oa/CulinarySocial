using CulinarySocial.Application.Features.Adaptations;
using CulinarySocial.Domain.Adaptations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <param name="RecipeId">Лише для створення</param>
/// <param name="AcceptOriginal">Лише для зміни: прибрати позначку «Оригінальний рецепт змінено»</param>
public sealed record AdaptationRequest(
    Guid RecipeId, string? Title, int Servings, string? Notes, IReadOnlyList<ReplacementInput>? Replacements, bool AcceptOriginal = false);

/// <summary>«Мої версії» рецептів — приватні: чужа версія повертає 404.</summary>
[ApiController]
[Authorize]
[Route("api")]
public sealed class AdaptationsController(ISender sender) : ControllerBase
{
    /// <summary>Мої версії, новіші першими; з recipeId — лише для цього рецепта.</summary>
    [HttpGet("me/adaptations")]
    [ProducesResponseType<IReadOnlyList<AdaptationSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdaptationSummaryDto>>> GetMine([FromQuery] Guid? recipeId, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMyAdaptationsQuery(recipeId), cancellationToken));

    /// <summary>Поточний оригінал із накладеними змінами, перерахований на порції версії.</summary>
    [HttpGet("adaptations/{id:guid}")]
    [ProducesResponseType<AdaptationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdaptationDetailDto>> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAdaptationQuery(id), cancellationToken));

    [HttpPost("adaptations")]
    [ProducesResponseType<AdaptationDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdaptationDetailDto>> Create(AdaptationRequest body, CancellationToken cancellationToken)
    {
        var adaptation = await sender.Send(
            new CreateAdaptationCommand(body.RecipeId, body.Title ?? string.Empty, body.Servings, body.Notes, body.Replacements ?? []), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = adaptation.Id }, adaptation);
    }

    [HttpPut("adaptations/{id:guid}")]
    [ProducesResponseType<AdaptationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdaptationDetailDto>> Update(Guid id, AdaptationRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(
            new UpdateAdaptationCommand(id, body.Title ?? string.Empty, body.Servings, body.Notes, body.Replacements ?? [], body.AcceptOriginal), cancellationToken));

    [HttpDelete("adaptations/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteAdaptationCommand(id), cancellationToken);
        return NoContent();
    }
}
