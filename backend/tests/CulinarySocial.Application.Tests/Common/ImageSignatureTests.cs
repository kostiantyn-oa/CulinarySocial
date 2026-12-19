using System.Text;
using CulinarySocial.Application.Common.Media;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class ImageSignatureTests
{
    [Fact]
    public void Jpeg() => ImageSignature.Detect([0xFF, 0xD8, 0xFF, 0xE0, 0x00]).ShouldBe(ImageFormat.Jpeg);

    [Fact]
    public void Png() => ImageSignature.Detect([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00]).ShouldBe(ImageFormat.Png);

    [Fact]
    public void Webp()
    {
        byte[] header = [.. Encoding.ASCII.GetBytes("RIFF"), 0x24, 0x00, 0x00, 0x00, .. Encoding.ASCII.GetBytes("WEBPVP8 ")];
        ImageSignature.Detect(header).ShouldBe(ImageFormat.Webp);
    }

    [Fact]
    public void ExeRenamedToJpg_IsUnknown() => ImageSignature.Detect("MZ\u0090\0"u8).ShouldBe(ImageFormat.Unknown);

    [Fact]
    public void SvgOrHtml_IsUnknown() => ImageSignature.Detect("<svg xmlns="u8).ShouldBe(ImageFormat.Unknown);

    [Fact]
    public void TooShort_IsUnknown() => ImageSignature.Detect([0xFF, 0xD8]).ShouldBe(ImageFormat.Unknown);
}
