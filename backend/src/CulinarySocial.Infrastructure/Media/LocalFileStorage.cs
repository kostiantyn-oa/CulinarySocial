using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Infrastructure.Media;

/// <summary>Файли на диску сервера. Шлях перевіряється, щоб «../» не вивів за межі папки сховища.</summary>
internal sealed class LocalFileStorage(IOptions<StorageOptions> options) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.LocalRootPath);
    private readonly string _publicBaseUrl = options.Value.PublicBaseUrl.TrimEnd('/');

    public async Task SaveAsync(string path, Stream content, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        // CreateNew: файл з таким ім'ям не перезаписується (ім'я — унікальний Guid)
        await using var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
    }

    public Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(path);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        return Task.CompletedTask;
    }

    public string GetPublicUrl(string path) => $"{_publicBaseUrl}/{path.Replace('\\', '/')}";

    private string Resolve(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Шлях виходить за межі сховища файлів.");
        }
        return fullPath;
    }
}
