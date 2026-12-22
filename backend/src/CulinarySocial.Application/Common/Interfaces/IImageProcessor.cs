using CulinarySocial.Application.Common.Media;

namespace CulinarySocial.Application.Common.Interfaces;

public sealed record ProcessedImage(byte[] Content, string ContentType, int Width, int Height);

/// <summary>
/// Перевіряє й нормалізує зображення: формат за вмістом, поворот за EXIF, зменшення,
/// перекодування у WebP без метаданих (EXIF з GPS-координатами не зберігається).
/// Некоректний файл → ValidationException з помилкою поля «file».
/// </summary>
public interface IImageProcessor
{
    /// <param name="maxDimension">Довша сторона після зменшення</param>
    ProcessedImage Process(byte[] content, int maxDimension = MediaConstraints.MaxDimension);
}
