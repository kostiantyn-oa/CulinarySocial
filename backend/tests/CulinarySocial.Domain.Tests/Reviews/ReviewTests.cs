using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Reviews;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Reviews;

public sealed class ReviewTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Recipe = Guid.CreateVersion7();
    private static readonly Guid User = Guid.CreateVersion7();

    [Fact]
    public void Create_TrimsText()
    {
        var review = Review.Create(Recipe, User, 5, "  Смачно!  ", []);
        review.Rating.ShouldBe(5);
        review.Text.ShouldBe("Смачно!");
        review.HasPhotos.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Create_RatingOutOfRange_Throws(int rating)
        => Should.Throw<DomainException>(() => Review.Create(Recipe, User, rating, "Текст", []));

    [Fact]
    public void Create_EmptyText_Throws() => Should.Throw<DomainException>(() => Review.Create(Recipe, User, 4, "   ", []));

    [Fact]
    public void Create_TooManyPhotos_Throws()
        => Should.Throw<DomainException>(() => Review.Create(Recipe, User, 4, "Текст", Enumerable.Range(0, 6).Select(_ => Guid.CreateVersion7()).ToList()));

    [Fact]
    public void Edit_KeepsExistingPhotoRows_AndReorders()
    {
        var a = Guid.CreateVersion7();
        var b = Guid.CreateVersion7();
        var c = Guid.CreateVersion7();
        var review = Review.Create(Recipe, User, 4, "Текст", [a, b]);
        var photoB = review.Photos.Single(p => p.MediaId == b);

        review.Edit(3, "Новий текст", [b, c]);

        review.Photos.Select(p => p.MediaId).ShouldBe(new[] { b, c }, ignoreOrder: true);
        review.Photos.Single(p => p.MediaId == b).ShouldBeSameAs(photoB);
        photoB.Order.ShouldBe(0);
    }

    [Fact]
    public void AuthorReply_KeepsFirstReplyTime()
    {
        var review = Review.Create(Recipe, User, 5, "Текст", []);
        review.SetAuthorReply("Дякую!", Now);
        review.SetAuthorReply("Дякую за відгук!", Now.AddHours(1));

        review.AuthorReply.ShouldBe("Дякую за відгук!");
        review.AuthorReplyAt.ShouldBe(Now);
    }
}
