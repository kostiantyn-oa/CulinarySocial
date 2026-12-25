using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Admin;

public sealed class AdminRulesTests
{
    private static User NewUser() => User.CreateWithPassword("a@a.ua", "olena", "Олена", "hash");

    [Fact]
    public void SetRoles_ReturnsOnlyChanges_AndKeepsBaseRole()
    {
        var user = NewUser();
        user.AddRole(Role.Chef);

        var (added, removed) = user.SetRoles([Role.Moderator]);

        string.Join(",", added).ShouldBe("Moderator");
        string.Join(",", removed).ShouldBe("Chef");
        user.HasRole(Role.User).ShouldBeTrue();
        user.HasRole(Role.Moderator).ShouldBeTrue();
        user.HasRole(Role.Chef).ShouldBeFalse();
    }

    [Fact]
    public void SetRoles_SameRoles_ChangesNothing()
    {
        var user = NewUser();
        user.AddRole(Role.Chef);

        var (added, removed) = user.SetRoles([Role.User, Role.Chef]);

        (added.Count + removed.Count).ShouldBe(0);
        user.Roles.Count.ShouldBe(2);
    }

    [Fact]
    public void SetRoles_DeletedAccount_Throws()
    {
        var user = NewUser();
        user.Deactivate(DateTimeOffset.UnixEpoch);

        Should.Throw<DomainException>(() => user.SetRoles([Role.Admin]));
    }

    [Fact]
    public void Unit_CanBeRenamed_AndRecalculated()
    {
        var unit = new Unit("стакан", "ст.", UnitGroup.Volume, 200m, 10);

        unit.Rename(" склянка ", " скл. ", 20);
        unit.ChangeConversion(UnitGroup.Volume, 250m);

        unit.Name.ShouldBe("склянка");
        unit.Abbreviation.ShouldBe("скл.");
        unit.SortOrder.ShouldBe(20);
        unit.FactorToBase.ShouldBe(250m);
        Should.Throw<DomainException>(() => unit.ChangeConversion(UnitGroup.Volume, 0m));
        Should.Throw<DomainException>(() => unit.Rename("склянка", " ", 20));
    }

    [Fact]
    public void Ingredient_OnlyRejected_CanBeReinstated()
    {
        var categoryId = Guid.NewGuid();
        var ingredient = Ingredient.Suggest("Топінамбур", Guid.NewGuid());
        Should.Throw<DomainException>(() => ingredient.Reinstate(categoryId));

        ingredient.Reject();
        ingredient.Reinstate(categoryId);

        ingredient.Status.ShouldBe(IngredientStatus.Approved);
        ingredient.CategoryId.ShouldBe(categoryId);
    }
}
