namespace CulinarySocial.Application.Common.Media;

public static class MediaConstraints
{
    /// <summary>Максимальний розмір файлу — 10 МБ (за специфікацією).</summary>
    public const long MaxUploadBytes = 10 * 1024 * 1024;

    /// <summary>Ліміт тіла запиту: файл + заголовки multipart.</summary>
    public const long MaxRequestBytes = MaxUploadBytes + 64 * 1024;

    /// <summary>Захист від «декомпресійної бомби»: маленький файл, що розпаковується в гігантське зображення.</summary>
    public const long MaxPixels = 50_000_000;

    /// <summary>Довша сторона після обробки. 2048 px достатньо для повноекранного перегляду.</summary>
    public const int MaxDimension = 2048;

    /// <summary>Якість WebP: 85 — помітно менший файл без видимих втрат.</summary>
    public const int WebpQuality = 85;

    public const string OutputContentType = "image/webp";
}
