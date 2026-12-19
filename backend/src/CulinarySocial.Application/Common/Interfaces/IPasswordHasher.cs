namespace CulinarySocial.Application.Common.Interfaces;

public enum PasswordCheckResult
{
    Failed,
    Success,
    /// <summary>Пароль вірний, але хеш застарілого формату — варто перехешувати.</summary>
    SuccessRehashNeeded,
}

public interface IPasswordHasher
{
    string Hash(string password);
    PasswordCheckResult Verify(string passwordHash, string providedPassword);
}
