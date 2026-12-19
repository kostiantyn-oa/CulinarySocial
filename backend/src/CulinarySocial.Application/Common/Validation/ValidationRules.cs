using CulinarySocial.Domain.Users;
using FluentValidation;

namespace CulinarySocial.Application.Common.Validation;

/// <summary>
/// Спільні правила валідації (реєстрація, скидання і зміна пароля, профіль).
/// Cascade(Stop): для порожнього пароля — лише «Вкажіть пароль», а не чотири повідомлення,
/// і наступні правила не отримають null.
/// </summary>
public static class ValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop) // перша помилка зупиняє перевірку поля: одне зрозуміле повідомлення
            .NotEmpty().WithMessage("Вкажіть email.")
            .MaximumLength(UserConstraints.EmailMaxLength).WithMessage("Email задовгий.")
            .EmailAddress().WithMessage("Невірний формат email.");

    /// <summary>Пароль: 8–128 символів, хоча б одна літера та одна цифра.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop) // перша помилка зупиняє перевірку поля: одне зрозуміле повідомлення
            .NotEmpty().WithMessage("Вкажіть пароль.")
            .MinimumLength(UserConstraints.PasswordMinLength)
                .WithMessage($"Пароль має містити щонайменше {UserConstraints.PasswordMinLength} символів.")
            .MaximumLength(UserConstraints.PasswordMaxLength)
                .WithMessage($"Пароль має містити не більше {UserConstraints.PasswordMaxLength} символів.")
            .Must(p => p.Any(char.IsLetter)).WithMessage("Пароль має містити хоча б одну літеру.")
            .Must(p => p.Any(char.IsDigit)).WithMessage("Пароль має містити хоча б одну цифру.");

    public static IRuleBuilderOptions<T, string> ValidUserName<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop) // перша помилка зупиняє перевірку поля: одне зрозуміле повідомлення
            .NotEmpty().WithMessage("Вкажіть @username.")
            .Must(u => UserNameRules.IsValidFormat(User.NormalizeUserName(u)))
                .WithMessage($"@username: {UserConstraints.UserNameMinLength}–{UserConstraints.UserNameMaxLength} символів — латинські літери, цифри, «_» і «.»; на початку й у кінці — літера або цифра.")
            .Must(u => !UserNameRules.IsReserved(User.NormalizeUserName(u)))
                .WithMessage("Цей @username зарезервовано.");

    public static IRuleBuilderOptions<T, string> ValidDisplayName<T>(this IRuleBuilderInitial<T, string> rule)
        => rule
            .Cascade(CascadeMode.Stop) // перша помилка зупиняє перевірку поля: одне зрозуміле повідомлення
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Вкажіть ім'я.")
            .MaximumLength(UserConstraints.DisplayNameMaxLength)
                .WithMessage($"Ім'я має містити не більше {UserConstraints.DisplayNameMaxLength} символів.");
}
