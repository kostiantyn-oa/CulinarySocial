using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Common.Media;
using CulinarySocial.Application.Features.Media;
using CulinarySocial.Application.Features.Media.DeleteMedia;
using CulinarySocial.Application.Features.Media.UploadMedia;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

[ApiController]
[Route("api/media")]
[Authorize]
public sealed class MediaController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Завантаження зображення (multipart/form-data, поле «file»): JPEG/PNG/WebP до 10 МБ.
    /// Повертає mediaId — його передають у рецепт, відгук або профіль.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(MediaConstraints.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MediaConstraints.MaxRequestBytes)]
    [ProducesResponseType<MediaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<MediaResponse>> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new ValidationException(new[] { new ValidationFailure("file", "Оберіть файл зображення.") });
        }

        await using var stream = file.OpenReadStream();
        return Ok(await sender.Send(new UploadMediaCommand(stream, file.Length), cancellationToken));
    }

    /// <summary>Видалення файлу (власник або модератор).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteMediaCommand(id), cancellationToken);
        return NoContent();
    }
}
