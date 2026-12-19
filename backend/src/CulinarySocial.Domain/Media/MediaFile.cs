using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Media;

/// <summary>
/// Завантажене зображення. Path — відносний шлях у сховищі (2026/12/{id}.webp);
/// сховище (диск, пізніше хмара) приховане за IFileStorage.
/// </summary>
public sealed class MediaFile : AuditableEntity
{
    public const int PathMaxLength = 300;
    public const int ContentTypeMaxLength = 100;

    private MediaFile() { } // для EF Core

    public MediaFile(Guid ownerId, string path, string contentType, long size, int width, int height)
    {
        OwnerId = ownerId;
        Path = path;
        ContentType = contentType;
        Size = size;
        Width = width;
        Height = height;
    }

    /// <summary>Для імені файлу: id відомий до збереження в БД (Guid v7 генерується в домені).</summary>
    public static Guid NewId() => Guid.CreateVersion7();

    public MediaFile(Guid id, Guid ownerId, string path, string contentType, long size, int width, int height)
        : this(ownerId, path, contentType, size, width, height)
    {
        Id = id;
    }

    public Guid OwnerId { get; private set; }
    public string Path { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long Size { get; private set; }
    /// <summary>Розміри в пікселях — фронтенд резервує місце під фото, і сторінка не «стрибає».</summary>
    public int Width { get; private set; }
    public int Height { get; private set; }
}
