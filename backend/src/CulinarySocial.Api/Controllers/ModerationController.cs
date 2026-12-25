using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Application.Features.Verification;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Moderation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record ReviewBody(string? Comment);

public sealed record ResolveReportsBody(ModerationDecision Decision, string? Reason, SanctionInput? Sanction);

public sealed record SanctionBody(SanctionInput Sanction, string? Reason);

public sealed record ReasonBody(string? Reason);

public sealed record MergeIngredientBody(Guid TargetId);

/// <summary>Панель модерації: скарги, повторна перевірка, верифікація, інгредієнти, санкції, журнал.</summary>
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

    /// <summary>Скільки записів чекає в кожній черзі.</summary>
    [HttpGet("counts")]
    public async Task<ActionResult<ModerationCountsDto>> GetCounts(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetModerationCountsQuery(), cancellationToken));

    /// <summary>Скарги на один об'єкт — один запис із лічильником; де їх більше, ті вгорі.</summary>
    [HttpGet("reports")]
    public async Task<ActionResult<PagedResult<ReportGroupDto>>> GetReports([FromQuery] GetReportsQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    /// <summary>Рішення щодо об'єкта: відхилити скарги, приховати, видалити або лише покарати автора.</summary>
    [HttpPost("reports/{targetType}/{targetId:guid}/resolve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resolve(ModerationTargetType targetType, Guid targetId, ResolveReportsBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new ResolveReportsCommand(targetType, targetId, body.Decision, body.Reason, body.Sanction), cancellationToken);
        return NoContent();
    }

    [HttpPost("content/{targetType}/{targetId:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Restore(ModerationTargetType targetType, Guid targetId, ReasonBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new RestoreContentCommand(targetType, targetId, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpGet("appeals")]
    public async Task<ActionResult<PagedResult<AppealDto>>> GetAppeals([FromQuery] GetAppealsQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    [HttpPost("appeals/{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ApproveAppeal(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveAppealCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("appeals/{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RejectAppeal(Guid id, ReasonBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectAppealCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }

    [HttpGet("ingredients")]
    public async Task<ActionResult<PagedResult<PendingIngredientDto>>> GetIngredients([FromQuery] GetPendingIngredientsQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    [HttpPost("ingredients/{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveIngredient(Guid id, IngredientInput body, CancellationToken cancellationToken)
    {
        await sender.Send(new ApproveIngredientCommand(id, body), cancellationToken);
        return NoContent();
    }

    [HttpPost("ingredients/{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RejectIngredient(Guid id, ReasonBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new RejectIngredientCommand(id, body.Reason), cancellationToken);
        return NoContent();
    }

    /// <summary>Об'єднати з наявним: рецепти, списки покупок і версії переходять на нього.</summary>
    [HttpPost("ingredients/{id:guid}/merge")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MergeIngredient(Guid id, MergeIngredientBody body, CancellationToken cancellationToken)
    {
        await sender.Send(new MergeIngredientCommand(id, body.TargetId), cancellationToken);
        return NoContent();
    }

    /// <summary>Стан користувача й історія санкцій.</summary>
    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<ModerationUserDto>> GetUser(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetModerationUserQuery(id), cancellationToken));

    /// <summary>Попередження, тимчасове або постійне блокування. 403 — модераторів карає лише адміністратор.</summary>
    [HttpPost("users/{id:guid}/sanctions")]
    [ProducesResponseType<ModerationUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ModerationUserDto>> Sanction(Guid id, SanctionBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SanctionUserCommand(id, body.Sanction, body.Reason), cancellationToken));

    [HttpPost("users/{id:guid}/unblock")]
    public async Task<ActionResult<ModerationUserDto>> Unblock(Guid id, ReasonBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UnblockUserCommand(id, body.Reason), cancellationToken));

    /// <summary>Журнал: хто, що, коли й чому.</summary>
    [HttpGet("log")]
    public async Task<ActionResult<PagedResult<ModerationLogDto>>> GetLog([FromQuery] GetModerationLogQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));
}
