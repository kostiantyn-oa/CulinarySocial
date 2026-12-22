using CulinarySocial.Application.Features.Feed;
using FluentValidation.TestHelper;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Feed;

public sealed class FeedTests
{
    private static readonly Guid A = Guid.CreateVersion7();
    private static readonly Guid B = Guid.CreateVersion7();
    private static readonly Guid C = Guid.CreateVersion7();

    [Fact]
    public void Rank_SumsLikesAndReviews()
    {
        var top = TopAuthors.Rank(new Dictionary<Guid, int> { [A] = 3, [B] = 1 }, new Dictionary<Guid, int> { [B] = 4 }, 10);
        top.Select(a => a.AuthorId).ShouldBe(new[] { B, A });
        top[0].ShouldBe(new AuthorActivity(B, 1, 4));
    }

    [Fact]
    public void Rank_TieGoesToMoreReviews()
        => TopAuthors.Rank(new Dictionary<Guid, int> { [A] = 3, [B] = 1 }, new Dictionary<Guid, int> { [B] = 2 }, 10)[0].AuthorId.ShouldBe(B);

    [Fact]
    public void Rank_TakesOnlyRequestedCount()
        => TopAuthors.Rank(new Dictionary<Guid, int> { [A] = 3, [B] = 2, [C] = 1 }, new Dictionary<Guid, int>(), 2).Count.ShouldBe(2);

    [Fact]
    public void Following_BadPage()
        => new GetFollowingFeedQueryValidator().TestValidate(new GetFollowingFeedQuery(0)).ShouldHaveValidationErrorFor(x => x.Page);

    [Fact]
    public void Popular_PageSizeTooLarge()
        => new GetPopularFeedQueryValidator().TestValidate(new GetPopularFeedQuery(1, 500)).ShouldHaveValidationErrorFor(x => x.PageSize);
}
