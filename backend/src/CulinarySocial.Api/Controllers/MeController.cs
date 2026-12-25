using CulinarySocial.Api.Auth;
using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Features.Auth;
using CulinarySocial.Application.Features.Me;
using CulinarySocial.Application.Features.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

/// <summary>Мій акаунт: профіль, харчовий профіль, налаштування, безпека, видалення.</summary>
[ApiController]
[Route("api/me")]
[Authorize]
public sealed class MeController(ISender sender) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<MyProfileDto>> GetProfile(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetMyProfileQuery(), cancellationToken));

    /// <summary>Ім'я, @username, біографія, місто, аватар (mediaId з POST /api/media), соцмережі.</summary>
    [HttpPut("profile")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MyProfileDto>> UpdateProfile(UpdateProfileCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    [HttpGet("diet-profile")]
    public async Task<ActionResult<DietProfileDto>> GetDietProfile(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetDietProfileQuery(), cancellationToken));

    /// <summary>Алергени, дієти, нелюбимі інгредієнти — приватні, бачить лише власник.</summary>
    [HttpPut("diet-profile")]
    public async Task<ActionResult<DietProfileDto>> UpdateDietProfile(UpdateDietProfileCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    [HttpGet("settings")]
    public async Task<ActionResult<SettingsDto>> GetSettings(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetSettingsQuery(), cancellationToken));

    [HttpPut("settings")]
    public async Task<ActionResult<SettingsDto>> UpdateSettings(UpdateSettingsCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    /// <summary>Які сповіщення отримувати; рішення модераторів приходять завжди.</summary>
    [HttpGet("settings/notifications")]
    public async Task<ActionResult<NotificationSettingsDto>> GetNotificationSettings(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetNotificationSettingsQuery(), cancellationToken));

    [HttpPut("settings/notifications")]
    public async Task<ActionResult<NotificationSettingsDto>> UpdateNotificationSettings(NotificationSettingsDto body, CancellationToken cancellationToken)
        => Ok(await sender.Send(new UpdateNotificationSettingsCommand(body), cancellationToken));

    /// <summary>Змінити (або вперше задати для Google-акаунта) пароль. Інші сесії завершуються.</summary>
    [HttpPut("password")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest body, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangePasswordCommand(body.CurrentPassword, body.NewPassword, RefreshTokenCookie.Read(Request)), cancellationToken);
        return NoContent();
    }

    /// <summary>Новий email: лист підтвердження йде на нову адресу.</summary>
    [HttpPut("email")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<UserResponse>> ChangeEmail(ChangeEmailCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    [HttpPost("google-link")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> LinkGoogle(LinkGoogleCommand command, CancellationToken cancellationToken)
        => Ok(await sender.Send(command, cancellationToken));

    [HttpDelete("google-link")]
    public async Task<ActionResult<UserResponse>> UnlinkGoogle(CancellationToken cancellationToken)
        => Ok(await sender.Send(new UnlinkGoogleCommand(), cancellationToken));

    /// <summary>Видалити акаунт: 30 днів на відновлення (вхід), далі — знеособлення.</summary>
    [HttpDelete]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAccount(DeleteAccountCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }
}

/// <summary>Тіло PUT /api/me/password (refresh token береться з cookie, а не з тіла).</summary>
public sealed record ChangePasswordRequest(string? CurrentPassword, string NewPassword);
