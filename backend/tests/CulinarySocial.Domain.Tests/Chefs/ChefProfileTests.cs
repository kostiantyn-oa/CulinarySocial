using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Chefs;

public sealed class ChefProfileTests
{
    private static ChefProfile NewProfile() => new(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch);

    [Fact]
    public void Update_NormalizesValues()
    {
        var profile = NewProfile();
        profile.Update([ChefSpecialization.Fish, ChefSpecialization.Fish], " 10 років ", " ");
        profile.Specializations.ShouldHaveSingleItem().ShouldBe("Fish");
        profile.Experience.ShouldBe("10 років");
        (profile.Workplace is null).ShouldBeTrue();
    }

    [Fact]
    public void TooManySpecializations_Fail()
        => Should.Throw<DomainException>(() => NewProfile().Update(
            [ChefSpecialization.Fish, ChefSpecialization.Meat, ChefSpecialization.Soups, ChefSpecialization.Grill], null, null));
}
