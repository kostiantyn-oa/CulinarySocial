using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Moderation;

public class ModerationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    // ---------- Скарги ----------

    [Theory]
    [InlineData(ModerationTargetType.Ingredient, ReportReason.Spam, null)]
    [InlineData(ModerationTargetType.Comment, ReportReason.WrongCategory, null)]
    [InlineData(ModerationTargetType.Recipe, ReportReason.Other, "  ")]
    public void Report_InvalidCombination_Throws(ModerationTargetType target, ReportReason reason, string? comment)
        => Should.Throw<DomainException>(() => new Report(Guid.NewGuid(), target, Guid.NewGuid(), reason, comment, Now));

    [Fact]
    public void Report_CanBeClosedOnce()
    {
        var report = new Report(Guid.NewGuid(), ModerationTargetType.Recipe, Guid.NewGuid(), ReportReason.WrongCategory, null, Now);
        report.Close(ReportStatus.Resolved);
        report.Status.ShouldBe(ReportStatus.Resolved);
        Should.Throw<DomainException>(() => report.Close(ReportStatus.Rejected));
    }

    // ---------- Приховати й повернути ----------

    [Fact]
    public void Recipe_HideAndUnhide_ReturnsToSite()
    {
        var recipe = PublishedRecipe();
        recipe.Hide();
        recipe.IsHidden.ShouldBeTrue();
        Should.Throw<DomainException>(() => recipe.Publish(Now)); // автор сам повернути не може

        recipe.Unhide();
        recipe.Status.ShouldBe(RecipeStatus.Published);
    }

    [Fact]
    public void Recipe_UnhideWithoutSteps_BecomesDraft()
    {
        var recipe = PublishedRecipe();
        recipe.Hide();
        recipe.SetSteps([]);
        recipe.Unhide();
        recipe.Status.ShouldBe(RecipeStatus.Draft);
    }

    [Fact]
    public void Unhide_VisibleContent_ChangesNothing()
    {
        var recipe = PublishedRecipe();
        recipe.Unhide();
        recipe.Status.ShouldBe(RecipeStatus.Published);

        var menu = MenuSet.CreateDraft(Guid.NewGuid(), "Сет", "set");
        menu.Unhide();
        menu.Status.ShouldBe(ContentStatus.Draft);
    }

    [Fact]
    public void HiddenReview_LosesAuthorsChoice()
    {
        var review = Review.Create(Guid.NewGuid(), Guid.NewGuid(), 5, "Смачно", []);
        review.SetAuthorsChoice(true);
        review.Hide();
        review.IsAuthorsChoice.ShouldBeFalse();
    }

    [Fact]
    public void HiddenComment_CannotBeRepliedTo()
    {
        var comment = Comment.ForRecipe(Guid.NewGuid(), Guid.NewGuid(), "Реклама");
        comment.Hide();
        Should.Throw<DomainException>(() => comment.Reply(Guid.NewGuid(), "Що?"));
    }

    // ---------- Санкції ----------

    [Fact]
    public void TemporaryBlock_ExpiresByItself()
    {
        var sanction = new UserSanction(Guid.NewGuid(), SanctionType.TemporaryBlock, 7, "Спам", Guid.NewGuid(), Now);
        var user = NewUser();
        user.Block(sanction.Until, sanction.Reason);

        user.IsBlocked(Now.AddDays(6)).ShouldBeTrue();
        user.IsBlocked(Now.AddDays(7)).ShouldBeFalse();
    }

    [Theory]
    [InlineData(SanctionType.TemporaryBlock, null)]
    [InlineData(SanctionType.TemporaryBlock, 0)]
    [InlineData(SanctionType.TemporaryBlock, 366)]
    [InlineData(SanctionType.PermanentBlock, 5)]
    [InlineData(SanctionType.Warning, 1)]
    public void Sanction_WrongDays_Throws(SanctionType type, int? days)
        => Should.Throw<DomainException>(() => new UserSanction(Guid.NewGuid(), type, days, "Причина", Guid.NewGuid(), Now));

    [Fact]
    public void Unblock_ClearsReasonAndTerm()
    {
        var user = NewUser();
        user.Block(null, "Спам");
        user.IsBlocked(Now.AddYears(5)).ShouldBeTrue();

        user.Unblock();
        user.Status.ShouldBe(UserStatus.Active);
        user.BlockReason.ShouldBeNull();
    }

    [Fact]
    public void DeletedAccount_CannotBeBlocked()
    {
        var user = NewUser();
        user.Deactivate(Now);
        Should.Throw<DomainException>(() => user.Block(null, "Спам")); // інакше блокування стерло б 30 днів на відновлення
    }

    // ---------- Повторна перевірка ----------

    [Theory]
    [InlineData(ModerationTargetType.Recipe, true)]
    [InlineData(ModerationTargetType.Post, true)]
    [InlineData(ModerationTargetType.MenuSet, true)]
    [InlineData(ModerationTargetType.Comment, false)]
    [InlineData(ModerationTargetType.User, false)]
    public void Appeal_OnlyForEditableContent(ModerationTargetType type, bool expected)
        => ContentAppeal.Supports(type).ShouldBe(expected);

    [Fact]
    public void Log_LongLabelIsShortened()
        => new ModerationAction(null, ModerationActionType.AutoHidden, ModerationTargetType.Comment, Guid.NewGuid(), new string('а', 500), null, Now)
            .Label.Length.ShouldBe(ModerationConstraints.LabelMaxLength);

    // ---------- Об'єднання інгредієнтів ----------

    [Fact]
    public void ReplaceIngredient_ChangesOnlyMatchingRows()
    {
        var (from, to, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var recipe = PublishedRecipe(from, other);
        recipe.ReplaceIngredient(from, to);
        recipe.AllIngredients.Select(i => i.IngredientId).ToHashSet().SetEquals([to, other]).ShouldBeTrue();
    }

    [Fact]
    public void ReplaceDislikedIngredient_DoesNotDuplicate()
    {
        var (from, to) = (Guid.NewGuid(), Guid.NewGuid());
        var user = NewUser();
        user.SetDietProfile([], [], [from, to]);
        user.ReplaceDislikedIngredient(from, to);
        user.DislikedIngredients.Single().IngredientId.ShouldBe(to);
    }

    private static User NewUser() => User.CreateWithPassword("a@b.ua", "olena", "Олена", "hash");

    private static Recipe PublishedRecipe(params Guid[] ingredientIds)
    {
        var ids = ingredientIds.Length == 0 ? [Guid.NewGuid()] : ingredientIds;
        var recipe = Recipe.CreateDraft(Guid.NewGuid(), "Борщ", "borshch");
        recipe.SetIngredientGroups([new IngredientGroupInput(null, null, ids.Select(id => new RecipeIngredientInput(null, id, null, null, null, false, true)).ToList())]);
        recipe.SetSteps([new StepInput(null, "Зварити", null, null)]);
        recipe.Publish(Now);
        return recipe;
    }
}
