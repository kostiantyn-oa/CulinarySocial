namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Очищення HTML з редактора TinyMCE за білим списком тегів і стилів (захист від XSS):
/// &lt;script&gt;, onclick, javascript:-посилання тощо видаляються на бекенді, бо браузерну перевірку легко обійти.
/// </summary>
public interface IHtmlSanitizer
{
    /// <summary>Очищений HTML або null, якщо після очищення не лишилося тексту.</summary>
    string? Sanitize(string? html);

    /// <summary>
    /// Текст блог-поста: те саме + мітки &lt;div data-embed data-id&gt; для рецептів, фото й відео.
    /// Самих img та iframe і тут немає — їх малює сайт за міткою.
    /// </summary>
    string? SanitizeArticle(string? html);
}
