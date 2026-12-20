using CulinarySocial.Application.Common.Text;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class YouTubeUrlTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/watch?feature=share&v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?t=42")]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("youtu.be/dQw4w9WgXcQ")]
    public void Normalize_KnownFormats(string url)
        => YouTubeUrl.Normalize(url).ShouldBe("https://www.youtube.com/watch?v=dQw4w9WgXcQ");

    [Theory]
    [InlineData("https://vimeo.com/123456")]
    [InlineData("https://evil.com/?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=short")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Normalize_Invalid_ReturnsNull(string url) => YouTubeUrl.Normalize(url).ShouldBeNull();
}
