using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Вкажіть email.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Вкажіть пароль.");
    }
}

internal sealed class LoginCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    AuthSessionIssuer sessionIssuer,
    TimeProvider timeProvider)
    : IRequestHandler<LoginCommand, AuthResult>
{
    private const string InvalidCredentials = "Невірний email або пароль.";

    // Хеш-«пустушка»: перевірка триває однаково, є користувач чи ні (не можна дізнатися, чи зареєстрований email)
    private static string? _dummyHash;

    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user?.PasswordHash is null)
        {
            _dummyHash ??= passwordHasher.Hash("timing-attack-protection-1");
            passwordHasher.Verify(_dummyHash, request.Password);
            throw new UnauthorizedException(InvalidCredentials);
        }

        var check = passwordHasher.Verify(user.PasswordHash, request.Password);
        if (check == PasswordCheckResult.Failed)
        {
            throw new UnauthorizedException(InvalidCredentials);
        }

        AccountStatusGuard.EnsureCanSignIn(user, timeProvider.GetUtcNow());

        if (check == PasswordCheckResult.SuccessRehashNeeded)
        {
            user.SetPasswordHash(passwordHasher.Hash(request.Password));
        }

        var (result, _) = sessionIssuer.Issue(user);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }
}
