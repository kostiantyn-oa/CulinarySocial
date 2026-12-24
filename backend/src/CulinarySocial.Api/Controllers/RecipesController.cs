using CulinarySocial.Api.Auth;
using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.CreateRecipe;
using CulinarySocial.Application.Features.Recipes.DeleteRecipe;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Application.Features.Recipes.GetRecipeForEdit;
using CulinarySocial.Application.Features.Recipes.GetRecipes;
using CulinarySocial.Application.Features.Recipes.GetSimilarRecipes;
using CulinarySocial.Application.Features.Recipes.LikeRecipe;
using CulinarySocial.Application.Features.Recipes.PublishRecipe;
using CulinarySocial.Application.Features.Recipes.RegisterView;
using CulinarySocial.Application.Features.Recipes.ScaleRecipe;
using CulinarySocial.Application.Features.Recipes.SetSignature;
using CulinarySocial.Application.Features.Recipes.UpdateRecipe;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

public sealed record SignatureRequest(bool IsSignature);

[ApiController]
[Route("api/recipes")]
public sealed class RecipesController(ISender sender) : ControllerBase
{
    /// <summary>Каталог опублікованих рецептів: пошук, фільтри, сортування, пагінація.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<RecipeCardDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RecipeCardDto>>> GetCatalog(
        [FromQuery] GetRecipesQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    /// <summary>Сторінка рецепта. Чернетку бачить лише автор, прихований — автор і модератори; іншим — 404.</summary>
    [HttpGet("{slug}")]
    [ProducesResponseType<RecipeDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> GetBySlug(string slug, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetRecipeQuery(slug), cancellationToken));

    /// <summary>Кількості інгредієнтів на N порцій (1–100).</summary>
    [HttpGet("{id:guid}/scale")]
    [ProducesResponseType<RecipeScaleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeScaleDto>> Scale(Guid id, [FromQuery] int servings, CancellationToken cancellationToken)
        => Ok(await sender.Send(new ScaleRecipeQuery(id, servings), cancellationToken));

    /// <summary>Схожі рецепти (категорія, кухня, теги, основні інгредієнти).</summary>
    [HttpGet("{id:guid}/similar")]
    [ProducesResponseType<IReadOnlyList<RecipeCardDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RecipeCardDto>>> GetSimilar(
        Guid id, [FromQuery] int limit = GetSimilarRecipesQuery.DefaultLimit, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetSimilarRecipesQuery(id, limit), cancellationToken));

    /// <summary>Створити чернетку. Помилки полів приходять з ключами «recipe.title», «recipe.steps[0].text»…</summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType<RecipeEditorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecipeEditorDto>> Create(SaveRecipeRequest recipe, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateRecipeCommand(recipe), cancellationToken);
        return CreatedAtAction(nameof(GetForEdit), new { id = result.Id }, result);
    }

    /// <summary>Рецепт для редактора (лише автор).</summary>
    [HttpGet("{id:guid}/edit")]
    [Authorize]
    [ProducesResponseType<RecipeEditorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeEditorDto>> GetForEdit(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetRecipeForEditQuery(id), cancellationToken));

    /// <summary>Зберегти зміни (рецепт цілком; id рядків — з попередньої відповіді).</summary>
    [HttpPut("{id:guid}")]
    [Authorize]
    [ProducesResponseType<RecipeEditorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecipeEditorDto>> Update(Guid id, SaveRecipeRequest recipe, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateRecipeCommand(id, recipe), cancellationToken));

    /// <summary>Опублікувати: підтверджений email, щонайменше 1 інгредієнт і 1 крок.</summary>
    [HttpPost("{id:guid}/publish")]
    [Authorize]
    [ProducesResponseType<RecipeEditorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RecipeEditorDto>> Publish(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new PublishRecipeCommand(id), cancellationToken));

    /// <summary>«Фірмовий»: лише кухар, до 5 своїх опублікованих рецептів (409 — ліміт).</summary>
    [HttpPut("{id:guid}/signature")]
    [Authorize(Policy = AuthorizationPolicies.Chef)]
    [ProducesResponseType<SignatureStateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SignatureStateDto>> SetSignature(Guid id, SignatureRequest body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new SetSignatureCommand(id, body.IsSignature), cancellationToken));

    /// <summary>Видалити (м'яко).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteRecipeCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Лайк («сподобалося») — ідемпотентно; повертає стан і актуальний лічильник.</summary>
    /// <summary>Перегляд сторінки — для статистики автора. Один раз на день з браузера (стежить фронтенд).</summary>
    [HttpPost("{id:guid}/view")]
    [EnableRateLimiting(RateLimitPolicies.View)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegisterView(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RegisterRecipeViewCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<LikeStateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LikeStateDto>> Like(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new LikeRecipeCommand(id), cancellationToken));

    [HttpDelete("{id:guid}/like")]
    [Authorize]
    [ProducesResponseType<LikeStateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LikeStateDto>> Unlike(Guid id, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UnlikeRecipeCommand(id), cancellationToken));
}
