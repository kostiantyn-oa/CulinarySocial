using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Common.Media;
using CulinarySocial.Application.Features.Assistant;
using CulinarySocial.Application.Features.Assistant.Common;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

/// <summary>
/// Culinary Assistant. 429 — вичерпано денний ліміт (code: UserLimit / ServiceLimit, availableAt),
/// 502 — модель двічі відповіла не за схемою, 503 — сервіс недоступний.
/// </summary>
[ApiController]
[Authorize]
[Route("api/assistant")]
public sealed class AssistantController(ISender sender) : ControllerBase
{
    /// <summary>Скільки запитів лишилося сьогодні й чи доступний помічник.</summary>
    [HttpGet("quota")]
    [ProducesResponseType<AssistantQuotaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AssistantQuotaDto>> GetQuota(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAssistantQuotaQuery(), cancellationToken));

    /// <summary>До трьох замін інгредієнта; варіанти з алергенами користувача відкидає код.</summary>
    [HttpPost("substitute")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<SubstituteResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SubstituteResultDto>> Substitute(SubstituteCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Адаптація під дієту: що замінити, вирішує код за довідником (крім «легшої»).</summary>
    [HttpPost("diet-adapt")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<DietAdaptResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<DietAdaptResultDto>> DietAdapt(DietAdaptCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Поради щодо іншої кількості порцій (самі кількості рахує GET /api/recipes/{id}/scale).</summary>
    [HttpPost("scaling-tips")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<ScalingTipsResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ScalingTipsResultDto>> ScalingTips(ScalingTipsCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Питання щодо рецепта; враховуються останні 6 повідомлень історії.</summary>
    [HttpPost("ask")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<AskResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AskResultDto>> Ask(AskCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command with { Question = command.Question ?? string.Empty, History = command.History ?? [] }, cancellationToken));

    /// <summary>Опис страви → фільтри каталогу. Самі рецепти шукає GET /api/recipes.</summary>
    [HttpPost("search-by-description")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<DescriptionFiltersDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<DescriptionFiltersDto>> SearchByDescription(SearchByDescriptionCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Вільний текст → продукти з довідника (простий перелік через кому — без ШІ).</summary>
    [HttpPost("parse-ingredients")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [ProducesResponseType<RecognizedProductsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RecognizedProductsDto>> ParseIngredients(ParseIngredientsCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Фото холодильника (multipart, поле «file») → продукти. Фото не зберігається.</summary>
    [HttpPost("recognize-photo")]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(RateLimitPolicies.Assistant)]
    [RequestSizeLimit(MediaConstraints.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MediaConstraints.MaxRequestBytes)]
    [ProducesResponseType<RecognizedProductsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RecognizedProductsDto>> RecognizePhoto(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new ValidationException([new ValidationFailure("file", "Оберіть фото.")]);
        }

        await using var stream = file.OpenReadStream();
        return Ok(await sender.Send(new RecognizePhotoCommand(stream, file.Length), cancellationToken));
    }

    /// <summary>«Корисно / некорисно» для отриманої відповіді (meta.requestId).</summary>
    [HttpPost("feedback")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Feedback(SendAssistantFeedbackCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
