using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Admin;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record UserRolesBody(IReadOnlyList<Role> Roles);

/// <summary>Адмін-панель: дашборд, користувачі й ролі, довідники, Culinary Assistant.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin")]
public sealed class AdminController(ISender sender) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardDto>> GetDashboard(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAdminDashboardQuery(), cancellationToken));

    // ---------- Користувачі ----------

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<AdminUserDto>>> GetUsers([FromQuery] GetAdminUsersQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    /// <summary>Повний перелік ролей. 409 — це останній адміністратор.</summary>
    [HttpPut("users/{id:guid}/roles")]
    [ProducesResponseType<AdminUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminUserDto>> UpdateRoles(Guid id, UserRolesBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateUserRolesCommand(id, body.Roles), cancellationToken));

    // ---------- Довідники: інгредієнти ----------

    [HttpGet("dictionaries/ingredients")]
    public async Task<ActionResult<PagedResult<AdminIngredientDto>>> GetIngredients([FromQuery] GetAdminIngredientsQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    [HttpPost("dictionaries/ingredients")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> CreateIngredient(IngredientInput body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SaveIngredientCommand(null, body), cancellationToken));

    /// <summary>Мітки дієт і алергени рецептів із цим інгредієнтом перераховуються одразу.</summary>
    [HttpPut("dictionaries/ingredients/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateIngredient(Guid id, IngredientInput body, CancellationToken cancellationToken)
    {
        await sender.Send(new SaveIngredientCommand(id, body), cancellationToken);
        return NoContent();
    }

    [HttpDelete("dictionaries/ingredients/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteIngredient(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteIngredientCommand(id), cancellationToken);
        return NoContent();
    }

    // ---------- Прості довідники: units, categories, cuisines, tags, ingredient-categories ----------

    [HttpGet("dictionaries/{type}")]
    public async Task<ActionResult<IReadOnlyList<AdminDictionaryItemDto>>> GetDictionary(string type, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAdminDictionaryQuery(type), cancellationToken));

    [HttpPost("dictionaries/{type}")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> CreateItem(string type, DictionaryItemInput body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SaveDictionaryItemCommand(type, null, body), cancellationToken));

    [HttpPut("dictionaries/{type}/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(string type, Guid id, DictionaryItemInput body, CancellationToken cancellationToken)
    {
        await sender.Send(new SaveDictionaryItemCommand(type, id, body), cancellationToken);
        return NoContent();
    }

    /// <summary>409 — запис використовується (крім тегів: їх буде знято).</summary>
    [HttpDelete("dictionaries/{type}/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(string type, Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDictionaryItemCommand(type, id), cancellationToken);
        return NoContent();
    }

    // ---------- Culinary Assistant ----------

    [HttpGet("ai-settings")]
    public async Task<ActionResult<AiSettingsDto>> GetAiSettings(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetAiSettingsQuery(), cancellationToken));

    /// <summary>Діє одразу, без перезапуску. 409 — справжній ШІ без ключа OpenRouter.</summary>
    [HttpPut("ai-settings")]
    [ProducesResponseType<AiSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AiSettingsDto>> UpdateAiSettings(UpdateAiSettingsCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    [HttpGet("ai-stats")]
    public async Task<ActionResult<AiStatsDto>> GetAiStats([FromQuery] int days = 7, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetAiStatsQuery(days), cancellationToken));
}
