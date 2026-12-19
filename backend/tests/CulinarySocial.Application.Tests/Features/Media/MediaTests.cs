using CulinarySocial.Application.Common.Media;
using CulinarySocial.Application.Features.Media.UploadMedia;
using FluentValidation.TestHelper;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Media;

public sealed class MediaTests
{
    [Fact]
    public void MediaPaths_YearMonthAndGuid()
    {
        var id = Guid.Parse("01a28fd4-902b-7d27-872b-9a3ce7462aae");
        MediaPaths.Create(id, new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero))
            .ShouldBe("2026/03/01a28fd4902b7d27872b9a3ce7462aae.webp");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(MediaConstraints.MaxUploadBytes + 1)]
    public void UploadValidator_RejectsEmptyAndTooLarge(long length)
        => new UploadMediaCommandValidator().TestValidate(new UploadMediaCommand(Stream.Null, length))
            .ShouldHaveValidationErrorFor("file");

    [Fact]
    public void UploadValidator_AcceptsExactlyTenMegabytes()
        => new UploadMediaCommandValidator().TestValidate(new UploadMediaCommand(Stream.Null, MediaConstraints.MaxUploadBytes))
            .ShouldNotHaveAnyValidationErrors();
}
