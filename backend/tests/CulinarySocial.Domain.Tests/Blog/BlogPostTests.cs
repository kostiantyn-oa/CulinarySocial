using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Blog;

public sealed class BlogPostTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    private static readonly BlogContent Empty = new(null, null, 1, []);

    private static BlogPost Draft() => BlogPost.CreateDraft(Guid.NewGuid(), "  Моя   історія ", "moia-istoriia");

    private static BlogContent Text(params Guid[] recipes) => new("<p>Текст</p>", "Текст", 3, recipes);

    [Fact]
    public void Draft_NormalizesTitle_AndIsNotPublished()
    {
        var post = Draft();
        post.Title.ShouldBe("Моя історія");
        post.Status.ShouldBe(ContentStatus.Draft);
        post.WasEverPublished.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyTitle_Throws(string title)
        => Should.Throw<DomainException>(() => BlogPost.CreateDraft(Guid.NewGuid(), title, "x"));

    [Fact]
    public void Publish_WithoutText_Throws()
    {
        var post = Draft();
        post.GetPublishProblems().Count.ShouldBe(1);
        Should.Throw<DomainException>(() => post.Publish(Now));
    }

    [Fact]
    public void Publish_KeepsFirstDate_AndFreezesSlug()
    {
        var post = Draft();
        post.Update("Назва", null, Text(), []);
        post.ChangeSlug("nazva");
        post.Publish(Now);
        post.Publish(Now.AddDays(1));

        post.PublishedAt.ShouldBe(Now);
        Should.Throw<DomainException>(() => post.ChangeSlug("insha"));
    }

    [Fact]
    public void PublishedPost_CannotBecomeEmpty()
    {
        var post = Draft();
        post.Update("Назва", null, Text(), []);
        post.Publish(Now);
        Should.Throw<DomainException>(() => post.Update("Назва", null, Empty, []));
    }

    [Fact]
    public void Update_KeepsExistingRows_AndRemovesMissing()
    {
        var (tagA, tagB) = (Guid.NewGuid(), Guid.NewGuid());
        var (borshch, varenyky) = (Guid.NewGuid(), Guid.NewGuid());
        var post = Draft();
        post.Update("Назва", null, Text(borshch, varenyky, borshch), [tagA, tagB]);
        var kept = post.Recipes.First(r => r.RecipeId == borshch);

        post.Update("Назва", null, Text(borshch), [tagB]);

        post.Recipes.Single().ShouldBe(kept);
        post.Tags.Single().TagId.ShouldBe(tagB);
    }

    [Fact]
    public void Limits_AreEnforced()
    {
        var post = Draft();
        var tags = Enumerable.Range(0, BlogConstraints.MaxTags + 1).Select(_ => Guid.NewGuid()).ToList();
        var recipes = Enumerable.Range(0, BlogConstraints.MaxRecipes + 1).Select(_ => Guid.NewGuid()).ToArray();
        Should.Throw<DomainException>(() => post.Update("Назва", null, Text(), tags));
        Should.Throw<DomainException>(() => post.Update("Назва", null, Text(recipes), []));
    }
}
