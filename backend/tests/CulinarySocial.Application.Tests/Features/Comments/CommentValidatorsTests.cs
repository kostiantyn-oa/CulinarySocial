using CulinarySocial.Application.Features.Comments;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Comments;

public sealed class CommentValidatorsTests
{
    private static readonly Guid Recipe = Guid.CreateVersion7();

    [Fact]
    public void Create_Valid()
        => new CreateCommentCommandValidator().TestValidate(new CreateCommentCommand(Recipe, null, null, null, "Дякую за рецепт!"))
            .ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Create_NoTarget()
        => new CreateCommentCommandValidator().TestValidate(new CreateCommentCommand(null, null, null, null, "Текст"))
            .ShouldHaveValidationErrorFor(x => x.RecipeId);

    [Fact]
    public void Create_TwoTargets()
        => new CreateCommentCommandValidator().TestValidate(new CreateCommentCommand(Recipe, Guid.CreateVersion7(), null, null, "Текст"))
            .ShouldHaveValidationErrorFor(x => x.RecipeId);

    [Fact]
    public void Create_TooLong()
        => new CreateCommentCommandValidator().TestValidate(new CreateCommentCommand(Recipe, null, null, null, new string('а', 1001)))
            .ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void Update_Empty()
        => new UpdateCommentCommandValidator().TestValidate(new UpdateCommentCommand(Guid.CreateVersion7(), "  "))
            .ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void Get_NoTarget()
        => new GetCommentsQueryValidator().TestValidate(new GetCommentsQuery(null, null, null))
            .ShouldHaveValidationErrorFor(x => x.RecipeId);
}
