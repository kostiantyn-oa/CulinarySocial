using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Comments;

public sealed class CommentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid RecipeId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void ForRecipe_TrimsText()
    {
        var comment = Comment.ForRecipe(RecipeId, UserId, "  Дякую!  ");
        comment.Text.ShouldBe("Дякую!");
        comment.RecipeId.ShouldBe(RecipeId);
        comment.ParentId.ShouldBeNull();
    }

    [Fact]
    public void ForRecipe_EmptyText_Throws() => Should.Throw<DomainException>(() => Comment.ForRecipe(RecipeId, UserId, "  "));

    [Fact]
    public void Reply_CopiesTarget_AndLinksParent()
    {
        var root = Comment.ForRecipe(RecipeId, UserId, "Питання");
        var reply = root.Reply(Guid.CreateVersion7(), "Відповідь");
        reply.ParentId.ShouldBe(root.Id);
        reply.RecipeId.ShouldBe(RecipeId);
    }

    [Fact]
    public void Reply_ToReply_Throws()
    {
        var reply = Comment.ForRecipe(RecipeId, UserId, "Питання").Reply(UserId, "Відповідь");
        Should.Throw<DomainException>(() => reply.Reply(UserId, "Ще глибше"));
    }

    [Fact]
    public void Reply_ToDeleted_Throws()
    {
        var root = Comment.ForRecipe(RecipeId, UserId, "Питання");
        root.Delete(Now);
        Should.Throw<DomainException>(() => root.Reply(UserId, "Відповідь"));
    }

    [Fact]
    public void Edit_SetsEditedOnlyWhenChanged()
    {
        var comment = Comment.ForRecipe(RecipeId, UserId, "Текст");
        comment.Edit(" Текст ");
        comment.IsEdited.ShouldBeFalse();
        comment.Edit("Новий текст");
        comment.IsEdited.ShouldBeTrue();
    }

    [Fact]
    public void Delete_IsSoft_AndBlocksEdit()
    {
        var comment = Comment.ForRecipe(RecipeId, UserId, "Текст");
        comment.Delete(Now);
        comment.IsDeleted.ShouldBeTrue();
        comment.DeletedAt.ShouldBe(Now);
        comment.Text.ShouldBe("Текст");
        Should.Throw<DomainException>(() => comment.Edit("Інше"));
    }
}
