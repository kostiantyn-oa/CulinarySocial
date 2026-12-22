namespace CulinarySocial.Application.Common.Exceptions;

/// <summary>
/// Вхід у видалений акаунт, який ще можна відновити (409 з кодом account_deactivated).
/// Фронтенд питає «Відновити акаунт?» і повторює вхід із restoreAccount: true.
/// </summary>
public sealed class AccountDeactivatedException(DateTimeOffset restoreUntil)
    : Exception("Акаунт видалено. Його можна відновити до " + restoreUntil.ToString("dd.MM.yyyy") + ".")
{
    public const string Code = "account_deactivated";

    public DateTimeOffset RestoreUntil { get; } = restoreUntil;
}
