using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Media;
using FluentValidation;
using FluentValidation.Results;
using SkiaSharp;

namespace CulinarySocial.Infrastructure.Media;

/// <summary>
/// Обробка зображень SkiaSharp (MIT): перевірка формату за вмістом, захист від декомпресійних бомб,
/// поворот за EXIF-орієнтацією, зменшення до 2048 px і перекодування у WebP.
/// Під час перекодування з пікселів метадані не переносяться — GPS-координати з фото телефона зникають.
/// </summary>
internal sealed class SkiaImageProcessor : IImageProcessor
{
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public ProcessedImage Process(byte[] content, int maxDimension = MediaConstraints.MaxDimension)
    {
        var format = ImageSignature.Detect(content);
        if (format == ImageFormat.Unknown)
        {
            throw Invalid("Підтримуються лише зображення JPEG, PNG і WebP.");
        }

        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data) ?? throw Invalid("Файл пошкоджений або не є зображенням.");

        if (!Matches(codec.EncodedFormat, format))
        {
            throw Invalid("Вміст файлу не відповідає формату зображення.");
        }

        if ((long)codec.Info.Width * codec.Info.Height > MediaConstraints.MaxPixels)
        {
            throw Invalid("Зображення має завелику роздільність (більше 50 мегапікселів).");
        }

        var disposables = new List<IDisposable>();
        try
        {
            var bitmap = SKBitmap.Decode(codec) ?? throw Invalid("Не вдалося прочитати зображення.");
            disposables.Add(bitmap);

            var oriented = ApplyOrientation(bitmap, codec.EncodedOrigin);
            if (!ReferenceEquals(oriented, bitmap))
            {
                disposables.Add(oriented);
            }

            var resized = ResizeToFit(oriented, maxDimension);
            if (!ReferenceEquals(resized, oriented))
            {
                disposables.Add(resized);
            }

            using var image = SKImage.FromBitmap(resized);
            using var encoded = image.Encode(SKEncodedImageFormat.Webp, MediaConstraints.WebpQuality)
                ?? throw Invalid("Не вдалося зберегти зображення.");

            return new ProcessedImage(encoded.ToArray(), MediaConstraints.OutputContentType, resized.Width, resized.Height);
        }
        finally
        {
            foreach (var item in disposables)
            {
                item.Dispose();
            }
        }
    }

    private static bool Matches(SKEncodedImageFormat encoded, ImageFormat detected) => (encoded, detected) switch
    {
        (SKEncodedImageFormat.Jpeg, ImageFormat.Jpeg) => true,
        (SKEncodedImageFormat.Png, ImageFormat.Png) => true,
        (SKEncodedImageFormat.Webp, ImageFormat.Webp) => true,
        _ => false,
    };

    /// <summary>
    /// Телефони зберігають фото «як є», а поворот записують в EXIF. Оскільки EXIF ми не зберігаємо,
    /// поворот застосовується до пікселів. Обробляються поворотні орієнтації (1, 3, 6, 8), які дають камери;
    /// дзеркальні (2, 4, 5, 7) на практиці трапляються рідко й лишаються як є.
    /// </summary>
    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        var (width, height, degrees) = origin switch
        {
            SKEncodedOrigin.BottomRight => (source.Width, source.Height, 180),
            SKEncodedOrigin.RightTop => (source.Height, source.Width, 90),
            SKEncodedOrigin.LeftBottom => (source.Height, source.Width, 270),
            _ => (0, 0, 0),
        };

        if (degrees == 0)
        {
            return source;
        }

        var rotated = new SKBitmap(width, height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(rotated);
        switch (degrees)
        {
            case 90:
                canvas.Translate(width, 0);
                break;
            case 180:
                canvas.Translate(width, height);
                break;
            case 270:
                canvas.Translate(0, height);
                break;
        }
        canvas.RotateDegrees(degrees);
        canvas.DrawBitmap(source, 0, 0, SKSamplingOptions.Default);
        return rotated;
    }

    private static SKBitmap ResizeToFit(SKBitmap source, int maxDimension)
    {
        var longest = Math.Max(source.Width, source.Height);
        if (longest <= maxDimension)
        {
            return source;
        }

        var scale = (double)maxDimension / longest;
        var info = new SKImageInfo(
            Math.Max(1, (int)Math.Round(source.Width * scale)),
            Math.Max(1, (int)Math.Round(source.Height * scale)),
            source.ColorType,
            source.AlphaType);

        return source.Resize(info, Sampling) ?? throw Invalid("Не вдалося зменшити зображення.");
    }

    private static ValidationException Invalid(string message)
        => new(new[] { new ValidationFailure("file", message) });
}
