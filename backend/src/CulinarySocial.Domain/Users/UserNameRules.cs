using System.Text.RegularExpressions;

namespace CulinarySocial.Domain.Users;

/// <summary>
/// Правила @username: 3–30 символів, латиниця в нижньому регістрі, цифри, «_» і «.»;
/// починається й закінчується літерою або цифрою; без «..». Частина імен зарезервована.
/// </summary>
public static partial class UserNameRules
{
    private static readonly HashSet<string> Reserved =
    [
        "admin", "administrator", "moderator", "moderation", "support", "system", "root",
        "api", "new", "edit", "me", "settings", "studio", "feed", "login", "register", "logout",
        "culinarysocial", "assistant", "null", "undefined",
    ];

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9_]|\\.(?!\\.))*[a-z0-9]$")]
    private static partial Regex FormatRegex();

    public static bool IsValidFormat(string userName)
        => userName.Length is >= UserConstraints.UserNameMinLength and <= UserConstraints.UserNameMaxLength
           && FormatRegex().IsMatch(userName);

    public static bool IsReserved(string userName) => Reserved.Contains(userName);
}
