using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Validation;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Auth.Register;

public sealed record RegisterCommand(string Email, string Password, string UserName, string DisplayName)
    : IRequest<AuthResult>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.UserName).ValidUserName();
        RuleFor(x => x.DisplayName).ValidDisplayName();
    }
}

/// <summary>Реєстрація: користуватися сайтом можна одразу (вхід автоматичний), публікувати — після підтвердження email.</summary>
internal sealed class RegisterCommandHandler(
    IApplicationDbContext db,
    IPasswordHasher passwordHasher,
    AuthSessionIssuer sessionIssuer,
    EmailConfirmationService emailConfirmation)
    : IRequestHandler<RegisterCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var userName = User.NormalizeUserName(request.UserName);

        // Унікальність — як помилки конкретних полів, щоб форма показала їх під полями
        var failures = new List<ValidationFailure>();
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            failures.Add(new ValidationFailure(nameof(RegisterCommand.Email), "Цей email уже зареєстровано."));
        }
        if (await db.Users.AnyAsync(u => u.UserName == userName, cancellationToken))
        {
            failures.Add(new ValidationFailure(nameof(RegisterCommand.UserName), "Цей @username уже зайнятий."));
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        var user = User.CreateWithPassword(email, userName, request.DisplayName, passwordHasher.Hash(request.Password));
        db.Users.Add(user);

        var confirmationToken = await emailConfirmation.CreateTokenAsync(user, cancellationToken);
        var (result, _) = await sessionIssuer.IssueAsync(user, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        await emailConfirmation.SendAsync(user, confirmationToken, cancellationToken);

        return result;
    }
}
