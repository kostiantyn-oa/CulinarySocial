using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Domain.Menus;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Menus;

public sealed class SaveMenuRequestValidatorTests
{
    private static readonly Guid Recipe = Guid.NewGuid();

    private static bool IsValid(SaveMenuRequest request) => new SaveMenuRequestValidator().Validate(request).IsValid;

    private static SaveMenuRequest Request(string title = "Свята вечеря", params SaveMenuSection[] sections)
        => new(title, null, null, MenuLayout.Sections, sections, []);

    [Fact]
    public void Draft_MayBeIncomplete()
        => IsValid(Request(sections: new SaveMenuSection(null, []))).ShouldBeTrue();

    [Fact]
    public void EmptyTitle_IsInvalid() => IsValid(Request(" ")).ShouldBeFalse();

    [Fact]
    public void DuplicateRecipeInSection_IsInvalid()
        => IsValid(Request(sections: new SaveMenuSection("Закуска", [Recipe, Recipe]))).ShouldBeFalse();

    [Fact]
    public void TooManySections_IsInvalid()
        => IsValid(Request(sections: Enumerable.Range(0, MenuConstraints.MaxSections + 1).Select(_ => new SaveMenuSection("С", [])).ToArray())).ShouldBeFalse();

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Guests_AreLimited(int guests, bool expected)
        => new ScaleMenuQueryValidator().Validate(new ScaleMenuQuery(Recipe, guests)).IsValid.ShouldBe(expected);
}
