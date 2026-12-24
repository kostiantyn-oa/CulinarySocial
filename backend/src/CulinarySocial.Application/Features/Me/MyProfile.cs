using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Validation;
using CulinarySocial.Application.Features.Chefs;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

public sealed record SocialLinkDto(SocialLinkType Type, string Url);

/// <summary>Профіль для форми налаштувань (публічний профіль — GET /api/users/{username}).</summary>
/// <param name="Chef">Кухарські поля; null — користувач не кухар</param>
public sealed record MyProfileDto(
    string DisplayName,
    string UserName,
    string? Bio,
    string? City,
    MediaRefDto? Avatar,
    IReadOnlyList<SocialLinkDto> SocialLinks,
    ChefProfileDto? Chef);

public sealed record GetMyProfileQuery : IRequest<MyProfileDto>;

/// <summary>PUT /api/me/profile — ім'я, @username, біографія, місто, аватар, соцмережі; Chef — лише для кухарів.</summary>
public sealed record UpdateProfileCommand(
    string DisplayName,
    string UserName,
    string? Bio,
    string? City,
    Guid? AvatarId,
    IReadOnlyList<SocialLinkDto>? SocialLinks,
    ChefProfileDto? Chef = null) : IRequest<MyProfileDto>;

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.DisplayName).ValidDisplayName();
        RuleFor(x => x.UserName).ValidUserName();
        RuleFor(x => x.Bio).MaximumLength(UserConstraints.BioMaxLength)
            .WithMessage($"Не більше {UserConstraints.BioMaxLength} символів.");
        RuleFor(x => x.City).MaximumLength(UserConstraints.CityMaxLength)
            .WithMessage($"Не більше {UserConstraints.CityMaxLength} символів.");
        When(x => x.Chef is not null, () =>
        {
            RuleFor(x => x.Chef!.Specializations).NotNull().Must(s => s.Distinct().Count() <= ChefConstraints.MaxSpecializations)
                .WithMessage($"Не більше {ChefConstraints.MaxSpecializations} спеціалізацій.");
            RuleForEach(x => x.Chef!.Specializations).IsInEnum();
            RuleFor(x => x.Chef!.Experience).MaximumLength(ChefConstraints.ExperienceMaxLength)
                .WithMessage($"Не більше {ChefConstraints.ExperienceMaxLength} символів.");
            RuleFor(x => x.Chef!.Workplace).MaximumLength(ChefConstraints.WorkplaceMaxLength)
                .WithMessage($"Не більше {ChefConstraints.WorkplaceMaxLength} символів.");
        });
        RuleForEach(x => x.SocialLinks).ChildRules(link =>
        {
            link.RuleFor(l => l.Type).IsInEnum();
            link.RuleFor(l => l.Url)
                .MaximumLength(UserConstraints.SocialLinkUrlMaxLength).WithMessage("Посилання задовге.")
                .Must(BeHttpUrl).WithMessage("Вкажіть повну адресу, що починається з https://");
        });
    }

    private static bool BeHttpUrl(string url)
        => string.IsNullOrWhiteSpace(url)
            || (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));
}

internal sealed class MyProfileReader(IApplicationDbContext db, IFileStorage fileStorage)
{
    public async Task<User> LoadAsync(Guid userId, CancellationToken cancellationToken)
        => await db.Users.Include(u => u.SocialLinks).Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

    public async Task<MyProfileDto> ToDtoAsync(User user, CancellationToken cancellationToken)
    {
        MediaRefDto? avatar = null;
        if (user.AvatarId is { } avatarId)
        {
            avatar = await db.MediaFiles.AsNoTracking()
                .Where(m => m.Id == avatarId)
                .Select(m => new { m.Id, m.Path, m.Width, m.Height })
                .FirstOrDefaultAsync(cancellationToken) is { } m
                ? new MediaRefDto(m.Id, fileStorage.GetPublicUrl(m.Path), m.Width, m.Height)
                : null;
        }

        return new MyProfileDto(
            user.DisplayName,
            user.UserName,
            user.Bio,
            user.City,
            avatar,
            user.SocialLinks.OrderBy(l => l.Type).Select(l => new SocialLinkDto(l.Type, l.Url)).ToList(),
            user.HasRole(Role.Chef)
                ? ChefProfileDto.From(await db.ChefProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken))
                : null);
    }
}

internal sealed class GetMyProfileQueryHandler(ICurrentUser currentUser, MyProfileReader reader)
    : IRequestHandler<GetMyProfileQuery, MyProfileDto>
{
    public async Task<MyProfileDto> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await reader.LoadAsync(currentUser.UserId ?? throw new UnauthorizedException(), cancellationToken);
        return await reader.ToDtoAsync(user, cancellationToken);
    }
}

internal sealed class UpdateProfileCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, MyProfileReader reader, TimeProvider timeProvider)
    : IRequestHandler<UpdateProfileCommand, MyProfileDto>
{
    public async Task<MyProfileDto> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var user = await reader.LoadAsync(userId, cancellationToken);

        var failures = new List<ValidationFailure>();
        var userName = User.NormalizeUserName(request.UserName);
        if (userName != user.UserName && await db.Users.AnyAsync(u => u.UserName == userName, cancellationToken))
        {
            failures.Add(new ValidationFailure(nameof(UpdateProfileCommand.UserName), "Цей @username уже зайнятий."));
        }
        // Аватар — лише власне завантаження: чужий mediaId підставити не вийде
        if (request.AvatarId is { } avatarId && avatarId != user.AvatarId
            && !await db.MediaFiles.AnyAsync(m => m.Id == avatarId && m.OwnerId == userId, cancellationToken))
        {
            failures.Add(new ValidationFailure(nameof(UpdateProfileCommand.AvatarId), "Фото не знайдено. Завантажте його ще раз."));
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        user.UpdateProfile(request.DisplayName, request.Bio, request.City);
        user.ChangeUserName(userName);
        user.SetAvatar(request.AvatarId);
        user.SetSocialLinks((request.SocialLinks ?? []).Select(l => (l.Type, l.Url)).ToList());
        if (request.Chef is { } chef && user.HasRole(Role.Chef))
        {
            var profile = await db.ChefProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
            if (profile is null)
            {
                profile = new ChefProfile(userId, timeProvider.GetUtcNow());
                db.ChefProfiles.Add(profile);
            }
            profile.Update(chef.Specializations, chef.Experience, chef.Workplace);
        }

        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToDtoAsync(user, cancellationToken);
    }
}
