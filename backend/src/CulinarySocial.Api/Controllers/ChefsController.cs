using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Chefs;
using CulinarySocial.Domain.Chefs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

[ApiController]
[Route("api/chefs")]
public sealed class ChefsController(ISender sender) : ControllerBase
{
    /// <summary>Верифіковані кухарі: пошук за ім'ям чи @username, фільтр за спеціалізацією.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ChefCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ChefCardDto>>> Get(
        [FromQuery] string? q, [FromQuery] ChefSpecialization? specialization, [FromQuery] int page = 1,
        [FromQuery] int pageSize = Paging.DefaultPageSize, CancellationToken cancellationToken = default)
        => Ok(await sender.Send(new GetChefsQuery(q, specialization, page, pageSize), cancellationToken));
}
