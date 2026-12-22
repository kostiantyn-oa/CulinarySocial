using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Google;

/// <summary>Вхід через Google: фронтенд отримує ID-токен від Google і передає його сюди.</summary>
/// <param name="RestoreAccount">true — користувач погодився відновити видалений акаунт (діє 30 днів)</param>
public sealed record GoogleSignInCommand(string IdToken, bool RestoreAccount = false) : IRequest<AuthResult>;

public sealed class GoogleSignInCommandValidator : AbstractValidator<GoogleSignInCommand>
{
    public GoogleSignInCommandValidator() => RuleFor(x => x.IdToken).NotEmpty().WithMessage("Немає токена Google.");
}

/// <summary>
/// 1) Користувач із цим GoogleId є → вхід.
/// 2) Є користувач із тим самим email → акаунти зливаються (лише якщо Google підтвердив email).
/// 3) Інакше → новий акаунт; @username і ім'я — з Google-профілю.
/// </summary>
internal sealed class GoogleSignInCommandHandler(
    IApplicationDbContext db,
    IGoogleTokenValidator googleTokenValidator,
    UserNameGenerator userNameGenerator,
    AuthSessionIssuer sessionIssuer,
    TimeProvider timeProvider)
    : IRequestHandler<GoogleSignInCommand, AuthResult>
{
    public async Task<AuthResult> Handle(GoogleSignInCommand request, CancellationToken cancellationToken)
    {
        var google = await googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken)
            ?? throw new UnauthorizedException("Не вдалося перевірити вхід через Google. Спробуйте ще раз.");

        var now = timeProvider.GetUtcNow();
        var isNewUser = false;

        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.GoogleId == google.Subject, cancellationToken);

        if (user is null)
        {
            // Без підтвердженого email злиття небезпечне: можна було б «захопити» чужий акаунт
            if (!google.EmailVerified)
            {
                throw new UnauthorizedException("Email у вашому Google-акаунті не підтверджено.");
            }

            var email = User.NormalizeEmail(google.Email);
            user = await db.Users
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

            if (user is not null)
            {
                if (user.GoogleId is not null)
                {
                    throw new ConflictException("Цей email уже прив'язаний до іншого Google-акаунта.");
                }

                user.LinkGoogle(google.Subject);
            }
            else
            {
                var userName = await userNameGenerator.GenerateAsync(google.Name, cancellationToken);
                var displayName = string.IsNullOrWhiteSpace(google.Name)
                    ? userName
                    : google.Name.Trim()[..Math.Min(google.Name.Trim().Length, UserConstraints.DisplayNameMaxLength)];

                user = User.CreateFromGoogle(email, userName, displayName, google.Subject);
                db.Users.Add(user);
                isNewUser = true;
            }
        }

        AccountStatusGuard.EnsureCanSignIn(user, now, request.RestoreAccount);

        var (result, _) = await sessionIssuer.IssueAsync(user, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return result with { IsNewUser = isNewUser };
    }
}
