using System.Globalization;
using System.Text;

namespace CulinarySocial.Domain.Common;

/// <summary>
/// Транслітерація українською офіційною системою (Постанова КМУ № 55 від 27.01.2010)
/// і slug-и для URL та @username: «Борщ полтавський» → «borshch-poltavskyi».
/// </summary>
public static class Transliteration
{
    private static readonly Dictionary<char, string> Letters = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "h", ['ґ'] = "g", ['д'] = "d", ['е'] = "e",
        ['є'] = "ie", ['ж'] = "zh", ['з'] = "z", ['и'] = "y", ['і'] = "i", ['ї'] = "i", ['й'] = "i",
        ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r",
        ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f", ['х'] = "kh", ['ц'] = "ts", ['ч'] = "ch",
        ['ш'] = "sh", ['щ'] = "shch", ['ь'] = "", ['ю'] = "iu", ['я'] = "ia",
        // російські літери, що трапляються в назвах страв та іменах
        ['ё'] = "io", ['ы'] = "y", ['э'] = "e", ['ъ'] = "",
    };

    /// <summary>На початку слова ці літери передаються інакше: Євген → Yevhen, Юлія → Yuliia.</summary>
    private static readonly Dictionary<char, string> WordStart = new()
    {
        ['є'] = "ye", ['ї'] = "yi", ['й'] = "y", ['ю'] = "yu", ['я'] = "ya",
    };

    private static readonly HashSet<char> Apostrophes = ['\'', '’', 'ʼ', '`', '‘'];

    /// <summary>Транслітерує текст у латиницю (нижній регістр); латиниця та інші символи лишаються, діакритика знімається.</summary>
    public static string ToLatin(string text)
    {
        var source = text.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var result = new StringBuilder(source.Length * 2);

        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];

            if (Apostrophes.Contains(c))
            {
                continue; // м'ясо → miaso
            }

            if (Letters.TryGetValue(c, out var latin))
            {
                var isWordStart = i == 0 || (!char.IsLetter(source[i - 1]) && !Apostrophes.Contains(source[i - 1]));
                if (isWordStart && WordStart.TryGetValue(c, out var initial))
                {
                    latin = initial;
                }
                else if (c == 'г' && i > 0 && source[i - 1] == 'з')
                {
                    latin = "gh"; // «зг» → «zgh», щоб не сплутати з «ж»: Згарда → Zgharda
                }

                result.Append(latin);
                continue;
            }

            AppendWithoutDiacritics(result, c); // é → e
        }

        return result.ToString();
    }

    /// <summary>Slug: латиниця, цифри та роздільник; решта символів стає роздільником, повтори схлопуються.</summary>
    public static string Slugify(string text, char separator = '-')
    {
        var latin = ToLatin(text);
        var result = new StringBuilder(latin.Length);

        foreach (var c in latin)
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                result.Append(c);
            }
            else if (result.Length > 0 && result[^1] != separator)
            {
                result.Append(separator);
            }
        }

        return result.ToString().Trim(separator);
    }

    private static void AppendWithoutDiacritics(StringBuilder result, char c)
    {
        if (char.IsSurrogate(c))
        {
            result.Append(c); // половинка емодзі: Normalize на ній кинув би виняток
            return;
        }

        foreach (var part in c.ToString().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(part) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(part);
            }
        }
    }
}
