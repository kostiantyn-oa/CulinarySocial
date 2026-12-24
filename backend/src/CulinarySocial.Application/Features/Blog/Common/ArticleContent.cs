using System.Net;
using System.Text.RegularExpressions;
using CulinarySocial.Domain.Blog;

namespace CulinarySocial.Application.Features.Blog.Common;

public enum EmbedKind
{
    Recipe,
    Image,
    YouTube,
}

/// <param name="Id">Recipe, Image — Guid; YouTube — 11 символів коду відео</param>
/// <param name="Caption">Підпис під фото (і текст для незрячих)</param>
public sealed record Embed(EmbedKind Kind, string Id, string? Caption);

/// <summary>
/// Вбудовані елементи поста. У тексті зберігається лише мітка
/// &lt;div data-embed="recipe" data-id="…"&gt;&lt;/div&gt;, а картку, фото чи відео малює сам сайт.
/// Тому в пост неможливо вставити чужий iframe або картинку-«трекер», а картка рецепта завжди свіжа.
/// Працює з уже очищеним HTML: серіалізатор бере атрибути в подвійні лапки й екранує їхній вміст.
/// </summary>
internal static partial class ArticleContent
{
    public const int CaptionMaxLength = 200;
    private const int WordsPerMinute = 180;

    [GeneratedRegex("""<div(?<attrs>(?:\s+[\w-]+="[^"]*")*)\s*>(?:(?!<div\b).)*?</div>""", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex DivBlock();

    [GeneratedRegex("""(?<name>[\w-]+)="(?<value>[^"]*)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Attribute();

    [GeneratedRegex("""</?div(?:\s+[\w-]+="[^"]*")*\s*>""", RegexOptions.IgnoreCase)]
    private static partial Regex DivTag();

    [GeneratedRegex("""</?(?:p|br|h[2-4]|ul|ol|li|blockquote|div)\b[^<>]*>""", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTag();

    [GeneratedRegex("""<[^<>]*>""")]
    private static partial Regex AnyTag();

    [GeneratedRegex("""^[A-Za-z0-9_-]{11}$""")]
    private static partial Regex YouTubeId();

    /// <summary>Залишає лише дозволені мітки в єдиному вигляді; решту div прибирає разом із тегом, але не з текстом.</summary>
    public static string? Normalize(string? html, Func<Embed, bool> isAllowed)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var kept = new List<Embed>();
        var marked = DivBlock().Replace(html, match =>
        {
            if (!TryRead(match, out var embed))
            {
                return match.Value; // звичайний div — тег зніметься нижче
            }
            if (!isAllowed(embed))
            {
                return string.Empty;
            }
            kept.Add(embed);
            return $"\u0001{kept.Count - 1}\u0002";
        });

        var clean = DivTag().Replace(marked, string.Empty);
        for (var i = 0; i < kept.Count; i++)
        {
            clean = clean.Replace($"\u0001{i}\u0002", Write(kept[i]), StringComparison.Ordinal);
        }

        clean = clean.Trim();
        return kept.Count == 0 && PlainText(clean).Length == 0 ? null : clean;
    }

    public static IReadOnlyList<Embed> Embeds(string? html)
        => html is null
            ? []
            : DivBlock().Matches(html).Select(m => TryRead(m, out var embed) ? embed : null).OfType<Embed>().ToList();

    public static IReadOnlyList<Guid> Ids(IEnumerable<Embed> embeds, EmbedKind kind)
        => embeds.Where(e => e.Kind == kind).Select(e => Guid.Parse(e.Id)).Distinct().ToList();

    /// <summary>Текст без тегів і вбудованих елементів.</summary>
    public static string PlainText(string? html)
    {
        if (html is null)
        {
            return string.Empty;
        }

        // «<p>раз</p><p>два</p>» — два слова, а «<b>с</b>іль» — одне
        var text = WebUtility.HtmlDecode(AnyTag().Replace(BlockTag().Replace(html, " "), string.Empty)).Replace('\u00A0', ' ');
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Час читання: ~180 слів за хвилину, щонайменше 1.</summary>
    public static int ReadingMinutes(string plainText)
    {
        var words = plainText.Split(' ', StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit));
        return Math.Max(1, (int)Math.Ceiling(words / (double)WordsPerMinute));
    }

    /// <summary>Початок тексту для картки: обрізаємо по слову.</summary>
    public static string? Excerpt(string plainText)
    {
        if (plainText.Length <= BlogConstraints.ExcerptMaxLength)
        {
            return plainText.Length == 0 ? null : plainText;
        }

        var cut = plainText[..(BlogConstraints.ExcerptMaxLength - 1)];
        var space = cut.LastIndexOf(' ');
        return (space > 0 ? cut[..space] : cut).TrimEnd(' ', ',', '.', '—', '-', ':', ';') + "…";
    }

    private static bool TryRead(Match match, out Embed embed)
    {
        embed = null!;
        var attributes = Attribute().Matches(match.Groups["attrs"].Value)
            .GroupBy(m => m.Groups["name"].Value.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => WebUtility.HtmlDecode(g.First().Groups["value"].Value));

        if (!attributes.TryGetValue("data-embed", out var kindName) || !attributes.TryGetValue("data-id", out var id))
        {
            return false;
        }

        switch (kindName)
        {
            case "recipe" or "image" when Guid.TryParse(id, out var guid):
                var caption = attributes.GetValueOrDefault("data-caption")?.Trim();
                embed = kindName == "recipe"
                    ? new Embed(EmbedKind.Recipe, guid.ToString(), null)
                    : new Embed(EmbedKind.Image, guid.ToString(), string.IsNullOrEmpty(caption) ? null : caption[..Math.Min(caption.Length, CaptionMaxLength)]);
                return true;
            case "youtube" when YouTubeId().IsMatch(id):
                embed = new Embed(EmbedKind.YouTube, id, null);
                return true;
            default:
                return false;
        }
    }

    private static string Write(Embed embed)
    {
        var caption = embed.Caption is null ? string.Empty : $" data-caption=\"{WebUtility.HtmlEncode(embed.Caption)}\"";
        return $"<div data-embed=\"{embed.Kind.ToString().ToLowerInvariant()}\" data-id=\"{embed.Id}\"{caption}></div>";
    }
}
