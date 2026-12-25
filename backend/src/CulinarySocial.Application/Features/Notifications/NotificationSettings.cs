using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Notifications;

/// <summary>Перемикачі вкладки «Сповіщення»: true — надходять.</summary>
public sealed record NotificationSettingsDto(bool NewContent, bool Comments, bool Replies, bool Reviews, bool Followers, bool AuthorsChoice)
{
    internal static NotificationSettingsDto From(NotificationPreferences p)
        => new(p.NewContent, p.Comments, p.Replies, p.Reviews, p.Followers, p.AuthorsChoice);
}

public sealed record GetNotificationSettingsQuery : IRequest<NotificationSettingsDto>;

public sealed record UpdateNotificationSettingsCommand(NotificationSettingsDto Settings) : IRequest<NotificationSettingsDto>;

public sealed class UpdateNotificationSettingsCommandValidator : AbstractValidator<UpdateNotificationSettingsCommand>
{
    public UpdateNotificationSettingsCommandValidator() => RuleFor(x => x.Settings).NotNull();
}

internal sealed class NotificationSettingsHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetNotificationSettingsQuery, NotificationSettingsDto>, IRequestHandler<UpdateNotificationSettingsCommand, NotificationSettingsDto>
{
    public async Task<NotificationSettingsDto> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        return NotificationSettingsDto.From(settings?.GetNotifications() ?? NotificationPreferences.Default);
    }

    public async Task<NotificationSettingsDto> Handle(UpdateNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var settings = await db.UserSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings(userId);
            db.UserSettings.Add(settings);
        }

        var dto = request.Settings;
        settings.SetNotifications(new NotificationPreferences(dto.NewContent, dto.Comments, dto.Replies, dto.Reviews, dto.Followers, dto.AuthorsChoice));
        await db.SaveChangesAsync(cancellationToken);
        return NotificationSettingsDto.From(settings.GetNotifications());
    }
}
