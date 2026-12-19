namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Сховище файлів. Зараз — диск сервера; згодом — хмара (S3, Azure Blob) без змін у бізнес-логіці.
/// Шляхи відносні: «2026/12/{id}.webp».
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string path, Stream content, CancellationToken cancellationToken = default);
    Task DeleteAsync(string path, CancellationToken cancellationToken = default);
    string GetPublicUrl(string path);
}
