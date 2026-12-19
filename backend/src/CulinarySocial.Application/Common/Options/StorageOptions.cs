namespace CulinarySocial.Application.Common.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Папка для файлів на диску. Порожньо — «uploads» у корені Api (вона в .gitignore).</summary>
    public string LocalRootPath { get; set; } = string.Empty;

    /// <summary>URL-префікс, за яким файли роздаються: /uploads/2026/12/….webp</summary>
    public string PublicBaseUrl { get; set; } = "/uploads";
}
