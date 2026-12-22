using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Validation;
using CulinarySocial.Application.Features.Auth;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

// ---------- Пароль ----------

/// <param name="CurrentPassword">Обов'язковий, якщо пароль уже є (для Google-акаунта — задати перший пароль)</param>
/// <param name="CurrentRefreshToken">З cookie: ця сесія лишається, інші завершуються</param>
public sealed record ChangePasswordCommand(string? CurrentPassword, string NewPassword, string? CurrentRefreshToken = null) : IRequest;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator() => RuleFor(x => x.NewPassword).StrongPassword();
}

internal sealed class ChangePasswordCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    IOpaqueTokenService opaqueTokenService,
    TimeProvider timeProvider)
    : IRequestHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await AccountGuard.LoadAsync(db, currentUser, cancellationToken);
        AccountGuard.VerifyPassword(user, request.CurrentPassword, passwordHasher, nameof(ChangePasswordCommand.CurrentPassword));

        user.SetPasswordHash(passwordHasher.Hash(request.NewPassword));

        // Пароль могли дізнатися: завершуємо всі інші сесії, поточна лишається
        var keepHash = request.CurrentRefreshToken is { } token ? opaqueTokenService.Hash(token) : null;
        await AccountGuard.RevokeSessionsAsync(db, user.Id, timeProvider.GetUtcNow(), keepHash, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- Email ----------

public sealed record ChangeEmailCommand(string NewEmail, string? CurrentPassword) : IRequest<UserResponse>;

public sealed class ChangeEmailCommandValidator : AbstractValidator<ChangeEmailCommand>
{
    public ChangeEmailCommandValidator() => RuleFor(x => x.NewEmail).ValidEmail();
}

/// <summary>Новий email треба підтвердити: лист іде на нову адресу, до підтвердження публікація недоступна.</summary>
internal sealed class ChangeEmailCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    EmailConfirmationService emailConfirmation,
    AvatarUrlResolver avatars)
    : IRequestHandler<ChangeEmailCommand, UserResponse>
{
    public async Task<UserResponse> Handle(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await AccountGuard.LoadAsync(db, currentUser, cancellationToken);
        AccountGuard.VerifyPassword(user, request.CurrentPassword, passwordHasher, nameof(ChangeEmailCommand.CurrentPassword));

        var email = User.NormalizeEmail(request.NewEmail);
        if (email != user.Email)
        {
            if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                throw new ValidationException([new ValidationFailure(nameof(ChangeEmailCommand.NewEmail), "Цей email уже зареєстровано.")]);
            }

            user.ChangeEmail(email);
            var token = await emailConfirmation.CreateTokenAsync(user, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await emailConfirmation.SendAsync(user, token, cancellationToken);
        }

        return UserResponse.From(user, await avatars.GetAsync(user.AvatarId, cancellationToken));
    }
}

// ---------- Google ----------

public sealed record LinkGoogleCommand(string IdToken) : IRequest<UserResponse>;

public sealed class LinkGoogleCommandValidator : AbstractValidator<LinkGoogleCommand>
{
    public LinkGoogleCommandValidator() => RuleFor(x => x.IdToken).NotEmpty().WithMessage("Немає токена Google.");
}

internal sealed class LinkGoogleCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IGoogleTokenValidator googleTokenValidator,
    AvatarUrlResolver avatars)
    : IRequestHandler<LinkGoogleCommand, UserResponse>
{
    public async Task<UserResponse> Handle(LinkGoogleCommand request, CancellationToken cancellationToken)
    {
        var user = await AccountGuard.LoadAsync(db, currentUser, cancellationToken);
        var google = await googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken)
            ?? throw new UnauthorizedException("Не вдалося перевірити Google-акаунт. Спробуйте ще раз.");

        if (await db.Users.AnyAsync(u => u.GoogleId == google.Subject && u.Id != user.Id, cancellationToken))
        {
            throw new ConflictException("Цей Google-акаунт уже прив'язаний до іншого користувача.");
        }

        // Email підтверджується лише тоді, коли Google засвідчив саме нашу адресу
        user.LinkGoogle(google.Subject, confirmsEmail: google.EmailVerified && User.NormalizeEmail(google.Email) == user.Email);
        await db.SaveChangesAsync(cancellationToken);
        return UserResponse.From(user, await avatars.GetAsync(user.AvatarId, cancellationToken));
    }
}

public sealed record UnlinkGoogleCommand : IRequest<UserResponse>;

internal sealed class UnlinkGoogleCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, AvatarUrlResolver avatars)
    : IRequestHandler<UnlinkGoogleCommand, UserResponse>
{
    public async Task<UserResponse> Handle(UnlinkGoogleCommand request, CancellationToken cancellationToken)
    {
        var user = await AccountGuard.LoadAsync(db, currentUser, cancellationToken);
        user.UnlinkGoogle(); // без пароля — DomainException: інакше не буде як увійти
        await db.SaveChangesAsync(cancellationToken);
        return UserResponse.From(user, await avatars.GetAsync(user.AvatarId, cancellationToken));
    }
}

// ---------- Видалення акаунта ----------

/// <param name="ConfirmUserName">Захист від випадкового натискання: @username треба ввести вручну</param>
/// <param name="Password">Обов'язковий, якщо в акаунта є пароль</param>
public sealed record DeleteAccountCommand(string ConfirmUserName, string? Password) : IRequest;

public sealed class DeleteAccountCommandValidator : AbstractValidator<DeleteAccountCommand>
{
    public DeleteAccountCommandValidator() => RuleFor(x => x.ConfirmUserName).NotEmpty().WithMessage("Введіть свій @username.");
}

/// <summary>
/// Профіль і рецепти зникають із сайту одразу; вхід протягом 30 днів відновлює акаунт,
/// після цього фонова задача знеособлює дані (AnonymizeExpiredAccountsCommand).
/// </summary>
internal sealed class DeleteAccountCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
    : IRequestHandler<DeleteAccountCommand>
{
    public async Task Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
    {
        var user = await AccountGuard.LoadAsync(db, currentUser, cancellationToken);
        if (User.NormalizeUserName(request.ConfirmUserName) != user.UserName)
        {
            throw new ValidationException([new ValidationFailure(nameof(DeleteAccountCommand.ConfirmUserName), "@username не збігається.")]);
        }
        AccountGuard.VerifyPassword(user, request.Password, passwordHasher, nameof(DeleteAccountCommand.Password));

        var now = timeProvider.GetUtcNow();
        user.Deactivate(now);
        await AccountGuard.RevokeSessionsAsync(db, user.Id, now, keepTokenHash: null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- Спільне ----------

internal static class AccountGuard
{
    public static async Task<User> LoadAsync(IApplicationDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        return await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();
    }

    /// <summary>Чутливі дії підтверджуються поточним паролем (якщо він є).</summary>
    public static void VerifyPassword(User user, string? password, IPasswordHasher passwordHasher, string field)
    {
        if (user.PasswordHash is null)
        {
            return; // Google-акаунт без пароля: вхід через Google уже підтвердив особу
        }
        if (string.IsNullOrEmpty(password) || passwordHasher.Verify(user.PasswordHash, password) == PasswordCheckResult.Failed)
        {
            throw new ValidationException([new ValidationFailure(field, "Невірний поточний пароль.")]);
        }
    }

    public static async Task RevokeSessionsAsync(
        IApplicationDbContext db, Guid userId, DateTimeOffset now, string? keepTokenHash, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.TokenHash != keepTokenHash)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.Revoke(now);
        }
    }
}
