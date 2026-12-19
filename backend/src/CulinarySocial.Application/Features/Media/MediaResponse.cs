using CulinarySocial.Domain.Media;

namespace CulinarySocial.Application.Features.Media;

/// <summary>Відповідь на завантаження: mediaId (його потім передають у рецепт, відгук, профіль) і URL для показу.</summary>
public sealed record MediaResponse(Guid Id, string Url, int Width, int Height, string ContentType, long Size)
{
    public static MediaResponse From(MediaFile media, string url)
        => new(media.Id, url, media.Width, media.Height, media.ContentType, media.Size);
}
