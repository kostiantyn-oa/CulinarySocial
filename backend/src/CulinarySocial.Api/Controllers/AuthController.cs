using CulinarySocial.Api.Auth;
using CulinarySocial.Api.Startup;
using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Features.Auth;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Application.Features.Auth.ConfirmEmail;
using CulinarySocial.Application.Features.Auth.ForgotPassword;
using CulinarySocial.Application.Features.Auth.GetCurrentUser;
using CulinarySocial.Application.Features.Auth.Google;
using CulinarySocial.Application.Features.Auth.Login;
using CulinarySocial.Application.Features.Auth.Logout;
using CulinarySocial.Application.Features.Auth.Refresh;
using CulinarySocial.Application.Features.Auth.Register;
using CulinarySocial.Application.Features.Auth.ResendConfirmation;
using CulinarySocial.Application.Features.Auth.ResetPassword;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CulinarySocial.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    /// <summary>Реєстрація email + пароль. Одразу виконує вхід; лист підтвердження — у консоль бекенда.</summary>
    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterCommand command, CancellationToken cancellationToken)
        => SignIn(await sender.Send(command, cancellationToken));

    /// <summary>Вхід email + пароль.</summary>
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginCommand command, CancellationToken cancellationToken)
        => SignIn(await sender.Send(command, cancellationToken));

    /// <summary>
    /// Вхід через Google (ID-токен від Google Identity Services). Якщо email збігається з наявним
    /// акаунтом — акаунти зливаються. isNewUser = true при створенні нового акаунта.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Google(GoogleSignInCommand command, CancellationToken cancellationToken)
        => SignIn(await sender.Send(command, cancellationToken));

    /// <summary>Новий access token за refresh token з cookie (з ротацією refresh token).</summary>
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Refresh)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = RefreshTokenCookie.Read(Request)
            ?? throw new UnauthorizedException("Сесію завершено. Увійдіть знову.");
        return SignIn(await sender.Send(new RefreshSessionCommand(refreshToken), cancellationToken));
    }

    /// <summary>Вихід: відкликає refresh token і видаляє cookie. Працює й після спливу access token.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(RefreshTokenCookie.Read(Request)), cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>
    /// Підтвердження email токеном із листа. POST, а не GET: поштові сервіси та антивіруси
    /// самі відкривають GET-посилання з листів і «використали» б одноразовий токен.
    /// </summary>
    [HttpPost("confirm-email")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Повторний лист підтвердження для поточного користувача.</summary>
    [HttpPost("resend-confirmation")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendConfirmation(CancellationToken cancellationToken)
    {
        await sender.Send(new ResendConfirmationCommand(), cancellationToken);
        return NoContent();
    }

    /// <summary>Лист для скидання пароля. Завжди 204 — не розкриває, чи зареєстрований email.</summary>
    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Новий пароль за токеном із листа. Завершує всі сесії користувача.</summary>
    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Поточний користувач (з access token).</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetCurrentUserQuery(), cancellationToken));

    private OkObjectResult SignIn(AuthResult result)
    {
        RefreshTokenCookie.Set(Response, result);
        return Ok(AuthResponse.From(result));
    }
}
