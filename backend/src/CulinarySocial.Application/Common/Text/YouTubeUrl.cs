using System.Text.RegularExpressions;

namespace CulinarySocial.Application.Common.Text;

/// <summary>Посилання на відео YouTube: перевірка та приведення до одного вигляду.</summary>
public static partial class YouTubeUrl
{
    // watch?v=, youtu.be/, shorts/, embed/, youtube-nocookie.com/embed/
    [GeneratedRegex(
        @"^(?:https?://)?(?:www\.|m\.)?(?:youtube\.com/(?:watch\?(?:.*&)?v=|shorts/|embed/)|youtu\.be/|youtube-nocookie\.com/embed/)(?<id>[A-Za-z0-9_-]{11})(?:[?&#/].*)?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    public static bool TryGetVideoId(string? url, out string videoId)
    {
        var match = Pattern().Match(url?.Trim() ?? string.Empty);
        videoId = match.Success ? match.Groups["id"].Value : string.Empty;
        return match.Success;
    }

    /// <summary>«https://youtu.be/abc…?t=10» → «https://www.youtube.com/watch?v=abc…»</summary>
    public static string? Normalize(string? url)
        => TryGetVideoId(url, out var id) ? $"https://www.youtube.com/watch?v={id}" : null;
}
