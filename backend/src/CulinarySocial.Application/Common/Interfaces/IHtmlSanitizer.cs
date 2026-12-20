namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Очищення HTML з редактора TinyMCE за білим списком тегів і стилів (захист від XSS):
/// &lt;script&gt;, onclick, javascript:-посилання тощо видаляються на бекенді, бо браузерну перевірку легко обійти.
/// </summary>
public interface IHtmlSanitizer
{
    /// <summary>Очищений HTML або null, якщо після очищення не лишилося тексту.</summary>
    string? Sanitize(string? html);
}
