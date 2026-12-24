using CulinarySocial.Api.Auth;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Collections;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.LikeRecipe;
using CulinarySocial.Domain.Menus;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

public sealed record MenuSectionBody(string? Title, IReadOnlyList<Guid>? RecipeIds);

public sealed record MenuBody(
    string? Title, string? Description, Guid? CoverId, MenuLayout Layout,
    IReadOnlyList<MenuSectionBody>? Sections, IReadOnlyList<Guid>? TagIds)
{
    internal SaveMenuRequest ToRequest() => new(
        Title ?? string.Empty, Description, CoverId, Layout,
        (Sections ?? []).Select(s => new SaveMenuSection(s.Title, s.RecipeIds ?? [])).ToList(), TagIds ?? []);
}

/// <summary>Сети меню: дивляться всі, складають лише верифіковані кухарі.</summary>
[ApiController]
[Route("api/menus")]
public sealed class MenusController(ISender sender) : ControllerBase
{
    /// <summary>Опубліковані сети, новіші першими: ?tag=slug, ?author=username, ?recipeId=.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<MenuSetCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MenuSetCardDto>>> GetList(
        [FromQuery] string? tag, [FromQuery] string? author, [FromQuery] Guid? recipeId, [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetMenusQuery(tag, author, recipeId, page, pageSize), cancellationToken));

    [HttpGet("tags")]
    [ProducesResponseType<IReadOnlyList<TagCountDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagCountDto>>> GetTags(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMenuTagsQuery(), cancellationToken));

    /// <summary>Чернетку бачить лише автор, прихований сет — ще й модератори; іншим — 404.</summary>
    [HttpGet("{slug}")]
    [ProducesResponseType<MenuSetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuSetDto>> GetBySlug(string slug, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMenuQuery(slug), cancellationToken));

    /// <summary>Інгредієнти всіх страв на N гостей: кожна страва — по порції на гостя.</summary>
    [HttpGet("{id:guid}/scale")]
    [ProducesResponseType<MenuScaleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MenuScaleDto>> Scale(Guid id, [FromQuery] int guests, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ScaleMenuQuery(id, guests), cancellationToken));

    [HttpGet("{id:guid}/edit")]
    [Authorize]
    [ProducesResponseType<MenuSetEditorDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MenuSetEditorDto>> GetForEdit(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMenuForEditQuery(id), cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<MenuSetEditorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MenuSetEditorDto>> Create(MenuBody body, CancellationToken cancellationToken)
    {
        var menu = await sender.Send(new CreateMenuCommand(body.ToRequest()), cancellationToken);
        return CreatedAtAction(nameof(GetForEdit), new { id = menu.Id }, menu);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<MenuSetEditorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MenuSetEditorDto>> Update(Guid id, MenuBody body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateMenuCommand(id, body.ToRequest()), cancellationToken));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<MenuSetEditorDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MenuSetEditorDto>> Publish(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new PublishMenuCommand(id), cancellationToken));

    /// <summary>Видалити свій сет можна й тоді, коли роль кухаря вже знято.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteMenuCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/like")]
    [Authorize]
    public async Task<ActionResult<LikeStateDto>> Like(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetMenuLikeCommand(id, true), cancellationToken));

    [HttpDelete("{id:guid}/like")]
    [Authorize]
    public async Task<ActionResult<LikeStateDto>> Unlike(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetMenuLikeCommand(id, false), cancellationToken));

    [HttpPost("{id:guid}/save")]
    [Authorize]
    public async Task<ActionResult<SaveStateDto>> Save(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetMenuSavedCommand(id, true), cancellationToken));

    [HttpDelete("{id:guid}/save")]
    [Authorize]
    public async Task<ActionResult<SaveStateDto>> Unsave(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetMenuSavedCommand(id, false), cancellationToken));

    /// <summary>Мої збережені сети — для сторінки «Мої колекції».</summary>
    [HttpGet("/api/me/saved-menus")]
    [Authorize]
    [ProducesResponseType<PagedResult<MenuSetCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MenuSetCardDto>>> GetSaved(
        [FromQuery] int page = 1, [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetSavedMenusQuery(page, pageSize), cancellationToken));
}
