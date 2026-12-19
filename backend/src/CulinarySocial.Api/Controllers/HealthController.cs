using CulinarySocial.Application.Features.Health;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <summary>Перевірка, що API працює (використовується і для перевірки проксі Vite).</summary>
[ApiController]
[Route("api/health")]
public sealed class HealthController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetHealthQuery(), cancellationToken));
}
