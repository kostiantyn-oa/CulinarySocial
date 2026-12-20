using CulinarySocial.Application.Common.Numbers;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class DecimalExtensionsTests
{
    [Theory]
    [InlineData("200.000", "200")]
    [InlineData("1.500", "1.5")]
    [InlineData("0.250", "0.25")]
    [InlineData("1000", "1000")]
    public void Trim_RemovesTrailingZeros(string value, string expected)
        => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture).Trim()
            .ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe(expected);

    [Fact]
    public void Trim_Null() => ((decimal?)null).Trim().ShouldBeNull();
}
