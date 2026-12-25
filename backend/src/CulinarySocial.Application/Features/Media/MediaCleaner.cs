using CulinarySocial.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Media;

/// <summary>
/// Видалення зображень разом із файлами на диску. Два кроки: рядки зникають у транзакції обробника, а файли — лише після
/// її успіху. Навпаки не можна: якби збереження не вдалося, сайт посилався б на файл, якого вже немає.
/// </summary>
internal sealed class MediaCleaner(IApplicationDbContext db, IFileStorage fileStorage)
{
    /// <returns>Шляхи файлів — для DeleteFilesAsync після SaveChanges</returns>
    public async Task<IReadOnlyList<string>> RemoveAsync(IReadOnlyCollection<Guid> mediaIds, CancellationToken cancellationToken)
    {
        if (mediaIds.Count == 0)
        {
            return [];
        }

        var media = await db.MediaFiles.Where(m => mediaIds.Contains(m.Id)).ToListAsync(cancellationToken);
        db.MediaFiles.RemoveRange(media);
        return media.Select(m => m.Path).ToList();
    }

    public async Task DeleteFilesAsync(IEnumerable<string> paths, CancellationToken cancellationToken)
    {
        foreach (var path in paths)
        {
            await fileStorage.DeleteAsync(path, cancellationToken);
        }
    }
}
