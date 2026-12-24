using System.Text.RegularExpressions;
using Ganss.Xss;
// У Ganss.Xss теж є IHtmlSanitizer — псевдонім прибирає неоднозначність
using IAppHtmlSanitizer = CulinarySocial.Application.Common.Interfaces.IHtmlSanitizer;

namespace CulinarySocial.Infrastructure.Security;

/// <summary>
/// HtmlSanitizer (білий список). Для «Авторських фішок» та «Історії рецепта»: форматування тексту,
/// заголовки, списки, цитати, посилання, колір. Зображень і iframe тут немає: фото рецепта — у галереї
/// й кроках, а відносні/протокол-відносні адреси картинок дозволили б вставити сторонні «пікселі»-трекери.
/// </summary>
internal sealed partial class HtmlContentSanitizer : IAppHtmlSanitizer
{
    private readonly HtmlSanitizer _sanitizer = CreateSanitizer();
    private readonly HtmlSanitizer _articleSanitizer = CreateArticleSanitizer();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    public string? Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var clean = _sanitizer.Sanitize(html).Trim();

        // TinyMCE для порожнього поля повертає «<p></p>» або «<p>&nbsp;</p>» — це не текст
        var text = Tags().Replace(clean, string.Empty).Replace("&nbsp;", " ").Trim();
        return text.Length == 0 ? null : clean;
    }

    // Порожній пост (без тексту й міток) відсіює ArticleContent
    public string? SanitizeArticle(string? html)
        => string.IsNullOrWhiteSpace(html) ? null : _articleSanitizer.Sanitize(html).Trim();

    private static HtmlSanitizer CreateArticleSanitizer()
    {
        var sanitizer = CreateSanitizer();
        sanitizer.AllowedTags.Add("div");
        sanitizer.AllowedAttributes.Add("data-embed");
        sanitizer.AllowedAttributes.Add("data-id");
        sanitizer.AllowedAttributes.Add("data-caption");
        return sanitizer;
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer();

        sanitizer.AllowedTags.Clear();
        foreach (var tag in new[] { "p", "br", "strong", "b", "em", "i", "u", "s", "h2", "h3", "h4", "ul", "ol", "li", "blockquote", "a", "span" })
        {
            sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedAttributes.Add("style");

        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedCssProperties.Add("color");
        sanitizer.AllowedCssProperties.Add("background-color");
        sanitizer.AllowedCssProperties.Add("text-align");

        sanitizer.AllowedSchemes.Clear();
        sanitizer.AllowedSchemes.Add("https");
        sanitizer.AllowedSchemes.Add("http");

        return sanitizer;
    }
}
