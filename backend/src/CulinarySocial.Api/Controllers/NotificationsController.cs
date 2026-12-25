using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Notifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Controllers;

/// <summary>Мої сповіщення. Лічильник фронтенд опитує кожні 30 секунд.</summary>
[ApiController]
[Authorize]
[Route("api/me/notifications")]
public sealed class NotificationsController(ISender sender) : ControllerBase
{
    /// <summary>?unreadOnly=true — вкладка «Непрочитані».</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> GetList([FromQuery] GetNotificationsQuery query, CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));

    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetUnreadCountQuery(), cancellationToken));

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkNotificationReadCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await sender.Send(new MarkAllNotificationsReadCommand(), cancellationToken);
        return NoContent();
    }
}
