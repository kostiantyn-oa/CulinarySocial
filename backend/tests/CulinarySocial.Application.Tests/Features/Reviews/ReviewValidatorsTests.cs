using CulinarySocial.Application.Features.Reviews;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Reviews;

public sealed class ReviewValidatorsTests
{
    private static readonly Guid Recipe = Guid.CreateVersion7();

    private static CreateReviewCommand Create(int rating = 5, string text = "Вийшло дуже смачно", int photos = 0)
        => new(Recipe, rating, text, Enumerable.Range(0, photos).Select(_ => Guid.CreateVersion7()).ToList());

    [Fact]
    public void Create_Valid() => new CreateReviewCommandValidator().TestValidate(Create(photos: 5)).ShouldNotHaveAnyValidationErrors();

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Create_RatingOutOfRange(int rating)
        => new CreateReviewCommandValidator().TestValidate(Create(rating)).ShouldHaveValidationErrorFor(x => x.Rating);

    [Fact]
    public void Create_EmptyText() => new CreateReviewCommandValidator().TestValidate(Create(text: " ")).ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void Create_TooManyPhotos() => new CreateReviewCommandValidator().TestValidate(Create(photos: 6)).ShouldHaveValidationErrorFor(x => x.PhotoIds);

    [Fact]
    public void Reply_Empty()
        => new ReplyToReviewCommandValidator().TestValidate(new ReplyToReviewCommand(Guid.CreateVersion7(), "")).ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void RecipeReviews_BadRatingFilter()
        => new GetRecipeReviewsQueryValidator().TestValidate(new GetRecipeReviewsQuery(Recipe, Rating: 7)).ShouldHaveValidationErrorFor(x => x.Rating);
}
