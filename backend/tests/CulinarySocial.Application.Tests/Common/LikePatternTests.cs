using CulinarySocial.Application.Common.Text;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class LikePatternTests
{
    [Theory]
    [InlineData("бор", "%бор%")]
    [InlineData("50%", "%50\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    [InlineData("c:\\x", "%c:\\\\x%")]
    public void Contains_EscapesWildcards(string input, string expected)
        => LikePattern.Contains(input).ShouldBe(expected);

    [Fact]
    public void StartsWith_AddsTrailingWildcard() => LikePattern.StartsWith("кар").ShouldBe("кар%");
}
