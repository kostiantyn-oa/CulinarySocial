using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Common;

public sealed class TransliterationTests
{
    [Theory]
    [InlineData("Борщ полтавський", "borshch-poltavskyi")] // приклад зі специфікації
    [InlineData("Згарда", "zgharda")]
    [InlineData("Юлія", "yuliia")]
    [InlineData("Їжак", "yizhak")]
    [InlineData("Євген Йосипенко", "yevhen-yosypenko")]
    [InlineData("М'ясо по-французьки", "miaso-po-frantsuzky")]
    [InlineData("Щастя", "shchastia")]
    [InlineData("Ґанок", "ganok")]
    [InlineData("Crème brûlée", "creme-brulee")]
    [InlineData("  Салат «Олів'є» №1!  ", "salat-olivie-1")]
    public void Slugify_UkrainianOfficialSystem(string input, string expected)
        => Transliteration.Slugify(input).ShouldBe(expected);

    [Fact]
    public void Slugify_CustomSeparator()
        => Transliteration.Slugify("Костянтин Рижиков", '_').ShouldBe("kostiantyn_ryzhykov");

    [Fact]
    public void Slugify_OnlyUnsupportedCharacters_ReturnsEmpty()
        => Transliteration.Slugify("寿司 🍣").ShouldBe("");
}
