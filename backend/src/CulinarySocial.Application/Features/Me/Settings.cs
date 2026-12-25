using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

/// <summary>Вигляд сайту, збережений у профілі: на новому пристрої тема така сама. Сповіщення — окремо: NotificationSettings.cs.</summary>
/// <param name="IsSaved">false — користувач ще не обирав тему: фронтенд збереже ту, що вже обрана в браузері</param>
public sealed record SettingsDto(ThemeMode ThemeMode, AccentColor AccentColor, bool IsSaved);

public sealed record GetSettingsQuery : IRequest<SettingsDto>;

public sealed record UpdateSettingsCommand(ThemeMode ThemeMode, AccentColor AccentColor) : IRequest<SettingsDto>;

public sealed class UpdateSettingsCommandValidator : AbstractValidator<UpdateSettingsCommand>
{
    public UpdateSettingsCommandValidator()
    {
        RuleFor(x => x.ThemeMode).IsInEnum();
        RuleFor(x => x.AccentColor).IsInEnum();
    }
}

internal sealed class GetSettingsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetSettingsQuery, SettingsDto>
{
    public async Task<SettingsDto> Handle(GetSettingsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        // Рядок налаштувань створюється при першому збереженні; до того — значення за замовчуванням
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        return settings is null
            ? new SettingsDto(ThemeMode.System, AccentColor.Mono, IsSaved: false)
            : new SettingsDto(settings.ThemeMode, settings.AccentColor, IsSaved: true);
    }
}

internal sealed class UpdateSettingsCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<UpdateSettingsCommand, SettingsDto>
{
    public async Task<SettingsDto> Handle(UpdateSettingsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var settings = await db.UserSettings.FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (settings is null)
        {
            settings = new UserSettings(userId);
            db.UserSettings.Add(settings);
        }

        settings.SetAppearance(request.ThemeMode, request.AccentColor);
        await db.SaveChangesAsync(cancellationToken);
        return new SettingsDto(settings.ThemeMode, settings.AccentColor, IsSaved: true);
    }
}
