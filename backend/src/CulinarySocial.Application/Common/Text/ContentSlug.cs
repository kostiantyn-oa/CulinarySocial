using CulinarySocial.Domain.Common;

namespace CulinarySocial.Application.Common.Text;

/// <summary>
/// Slug із назви транслітом: «Борщ полтавський» → borshch-poltavskyi; зайнято → -2, -3…
/// Спільний для рецептів, постів і сетів меню; new, edit і tags зарезервовані — збігаються з маршрутами.
/// </summary>
public static class ContentSlug
{
    private const int MaxBaseLength = 150;
    private static readonly HashSet<string> Reserved = ["new", "edit", "tags"];

    /// <param name="fallback">Для назви без літер, які можна транслітерувати</param>
    public static string CreateBase(string title, string fallback)
    {
        var slug = Transliteration.Slugify(title);
        if (slug.Length == 0)
        {
            return fallback;
        }
        return slug.Length > MaxBaseLength ? slug[..MaxBaseLength].TrimEnd('-') : slug;
    }

    /// <summary>Чи slug уже утворений із цієї основи (borshch або borshch-3) — тоді його не чіпаємо.</summary>
    public static bool Matches(string slug, string baseSlug)
        => slug == baseSlug
            || (slug.StartsWith(baseSlug + "-", StringComparison.Ordinal) && int.TryParse(slug[(baseSlug.Length + 1)..], out _));

    /// <param name="taken">Зайняті slug з такою самою основою (зокрема м'яко видалених записів)</param>
    public static string Pick(string baseSlug, IReadOnlySet<string> taken)
    {
        if (!Reserved.Contains(baseSlug) && !taken.Contains(baseSlug))
        {
            return baseSlug;
        }

        var n = 2;
        while (taken.Contains($"{baseSlug}-{n}"))
        {
            n++;
        }
        return $"{baseSlug}-{n}";
    }
}
