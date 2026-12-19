namespace CulinarySocial.Application.Common.Media;

public enum ImageFormat
{
    Unknown,
    Jpeg,
    Png,
    Webp,
}

/// <summary>
/// Визначає формат за «магічними байтами» на початку файлу, а не за розширенням чи Content-Type,
/// які клієнт може підробити.
/// </summary>
public static class ImageSignature
{
    private static ReadOnlySpan<byte> Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> Riff => "RIFF"u8;
    private static ReadOnlySpan<byte> Webp => "WEBP"u8;

    public static ImageFormat Detect(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return ImageFormat.Jpeg;
        }
        if (header.Length >= 8 && header[..8].SequenceEqual(Png))
        {
            return ImageFormat.Png;
        }
        if (header.Length >= 12 && header[..4].SequenceEqual(Riff) && header[8..12].SequenceEqual(Webp))
        {
            return ImageFormat.Webp;
        }
        return ImageFormat.Unknown;
    }
}
