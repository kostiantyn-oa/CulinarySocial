using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Collections;

public sealed class CollectionTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_TrimsAndIsNotDefault()
    {
        var collection = Collection.Create(UserId, "  На свята ", "  ", null, true);
        collection.Name.ShouldBe("На свята");
        collection.Description.ShouldBeNull();
        collection.IsPublic.ShouldBeTrue();
        collection.IsDefault.ShouldBeFalse();
        collection.EnsureCanBeDeleted(); // не кидає
    }

    [Fact]
    public void Create_EmptyName_Throws() => Should.Throw<DomainException>(() => Collection.Create(UserId, " ", null, null, false));

    [Fact]
    public void Default_IsPrivate_AndCannotBeDeleted()
    {
        var collection = Collection.CreateDefault(UserId);
        collection.Name.ShouldBe("Збережене");
        collection.IsPublic.ShouldBeFalse();
        Should.Throw<DomainException>(() => collection.EnsureCanBeDeleted());
    }

    [Fact]
    public void Default_CannotBeRenamed()
        => Should.Throw<DomainException>(() => Collection.CreateDefault(UserId).Update("Інше", null, null, false));

    [Fact]
    public void Default_CanChangeDescriptionAndVisibility()
    {
        var collection = Collection.CreateDefault(UserId);
        collection.Update("Збережене", "Що готую найчастіше", null, true);
        collection.IsPublic.ShouldBeTrue();
        collection.Description.ShouldBe("Що готую найчастіше");
    }
}
