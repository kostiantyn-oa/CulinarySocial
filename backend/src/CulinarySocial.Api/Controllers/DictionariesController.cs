using CulinarySocial.Application.Features.Dictionaries;
using CulinarySocial.Application.Features.Dictionaries.GetDictionary;
using CulinarySocial.Application.Features.Dictionaries.Ingredients;
using CulinarySocial.Application.Features.Dictionaries.SuggestIngredient;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

[ApiController]
[Route("api/dictionaries")]
public sealed class DictionariesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Автодоповнення інгредієнтів: ?q=бор&amp;limit=10. Без q — перші за алфавітом.
    /// ?ids=…&amp;ids=… — конкретні інгредієнти (назви для фільтрів каталогу з URL).
    /// </summary>
    [HttpGet("ingredients")]
    [ProducesResponseType<IReadOnlyList<IngredientDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IngredientDto>>> SearchIngredients(
        [FromQuery] string? q,
        [FromQuery] int limit = SearchIngredientsQuery.DefaultLimit,
        [FromQuery] List<Guid>? ids = null,
        CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new SearchIngredientsQuery(q, limit, ids), cancellationToken));

    /// <summary>Запропонувати новий інгредієнт (потрапляє на модерацію). Якщо такий уже є — повертає наявний.</summary>
    [HttpPost("ingredients/suggest")]
    [Authorize]
    [ProducesResponseType<SuggestIngredientResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SuggestIngredientResult>> SuggestIngredient(
        SuggestIngredientCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>
    /// Довідник: units, allergens, categories, cuisines, tags, ingredient-categories.
    /// Змінюються рідко, тому браузер може кешувати відповідь 5 хвилин.
    /// </summary>
    [HttpGet("{type}")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDictionary(string type, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetDictionaryQuery(type), cancellationToken));
}
