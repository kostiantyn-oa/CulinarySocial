namespace CulinarySocial.Application.Common.Text;

/// <summary>
/// Шаблони для ILIKE. Символи «%», «_» і «\» з пошукового рядка екрануються —
/// інакше запит «50%» знаходив би все підряд.
/// </summary>
public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Escape(string value)
        => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static string Contains(string value) => $"%{Escape(value)}%";

    public static string StartsWith(string value) => $"{Escape(value)}%";
}
