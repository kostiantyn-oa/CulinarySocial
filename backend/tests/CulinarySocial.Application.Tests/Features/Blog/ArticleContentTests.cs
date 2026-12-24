using CulinarySocial.Application.Common.Text;
using CulinarySocial.Application.Features.Blog;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Domain.Blog;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Blog;

public sealed class ArticleContentTests
{
    private const string Id = "0190f3a0-0000-7000-8000-000000000001";

    [Fact]
    public void Normalize_KeepsOnlyKnownEmbeds()
    {
        var html = $"""
            <p>Раз</p><div data-embed="recipe" data-id="{Id}">сміття</div><div data-id="dQw4w9WgXcQ" data-embed="youtube"></div>
            <div data-embed="iframe" data-id="{Id}"></div><div data-embed="recipe" data-id="не-guid"></div><div>просто текст</div>
            """;

        var clean = ArticleContent.Normalize(html, _ => true)!;

        clean.Contains($"""<div data-embed="recipe" data-id="{Id}"></div>""").ShouldBeTrue();
        clean.Contains("""<div data-embed="youtube" data-id="dQw4w9WgXcQ"></div>""").ShouldBeTrue();
        clean.Contains("просто текст").ShouldBeTrue();
        clean.Contains("iframe").ShouldBeFalse();
        clean.Contains("сміття").ShouldBeFalse();
        ArticleContent.Embeds(clean).Count.ShouldBe(2);
    }

    [Fact]
    public void Normalize_RemovesForbiddenEmbed()
        => ArticleContent.Normalize($"""<p>Текст</p><div data-embed="image" data-id="{Id}"></div>""", _ => false).ShouldBe("<p>Текст</p>");

    [Fact]
    public void Normalize_FindsEmbedInsideWrapper()
        => ArticleContent.Normalize($"""<div><div data-embed="recipe" data-id="{Id}"></div></div>""", _ => true)
            .ShouldBe($"""<div data-embed="recipe" data-id="{Id}"></div>""");

    [Fact]
    public void Caption_IsEncodedBack()
    {
        var clean = ArticleContent.Normalize(
            $"""<div data-embed="image" data-id="{Id}" data-caption="Борщ &quot;Полтавський&quot; &lt;script&gt;"></div>""", _ => true)!;

        clean.Contains("<script>").ShouldBeFalse();
        ArticleContent.Embeds(clean).Single().Caption.ShouldBe("Борщ \"Полтавський\" <script>");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("<p></p>")]
    [InlineData("<p>&nbsp;</p>")]
    [InlineData("<div data-embed=\"recipe\" data-id=\"x\"></div>")]
    public void Normalize_EmptyContent_IsNull(string? html) => (ArticleContent.Normalize(html, _ => true) is null).ShouldBeTrue();

    [Fact]
    public void PlainText_SeparatesBlocks_ButNotInlineTags()
        => ArticleContent.PlainText("<h2>Раз</h2><p><strong>с</strong>іль &amp; перець</p>").ShouldBe("Раз сіль & перець");

    [Theory]
    [InlineData(0, 1)]
    [InlineData(180, 1)]
    [InlineData(181, 2)]
    [InlineData(900, 5)]
    public void ReadingMinutes(int words, int expected)
        => ArticleContent.ReadingMinutes(string.Join(' ', Enumerable.Repeat("слово", words))).ShouldBe(expected);

    [Fact]
    public void Excerpt_CutsByWord()
    {
        var excerpt = ArticleContent.Excerpt(string.Join(' ', Enumerable.Repeat("слово", 100)))!;
        (excerpt.Length <= BlogConstraints.ExcerptMaxLength).ShouldBeTrue();
        excerpt.EndsWith("слово…").ShouldBeTrue();
        ArticleContent.Excerpt("Коротко.").ShouldBe("Коротко.");
    }

    [Theory]
    [InlineData("borshch", "borshch-3")]
    [InlineData("new", "new-2")]
    [InlineData("varenyky", "varenyky")]
    public void Slug_SkipsTakenAndReserved(string baseSlug, string expected)
        => ContentSlug.Pick(baseSlug, new HashSet<string> { "borshch", "borshch-2" }).ShouldBe(expected);

    [Fact]
    public void Validator_RequiresTitle_AndLimitsTags()
    {
        var validator = new SavePostRequestValidator();
        validator.Validate(new SavePostRequest("Назва", null, null, [])).IsValid.ShouldBeTrue();
        validator.Validate(new SavePostRequest(" ", null, null, [])).IsValid.ShouldBeFalse();
        var tags = Enumerable.Range(0, BlogConstraints.MaxTags + 1).Select(_ => Guid.NewGuid()).ToList();
        validator.Validate(new SavePostRequest("Назва", null, null, tags)).IsValid.ShouldBeFalse();
    }
}
