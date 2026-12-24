using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Menus;

public sealed class MenuSetTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Borshch = Guid.NewGuid();
    private static readonly Guid Uzvar = Guid.NewGuid();
    private static readonly Guid Kutia = Guid.NewGuid();

    private static MenuSet Menu(MenuLayout layout, params MenuSectionInput[] sections)
    {
        var menu = MenuSet.CreateDraft(Guid.NewGuid(), " Свята   вечеря ", "sviata-vecheria");
        Set(menu, layout, sections);
        return menu;
    }

    private static void Set(MenuSet menu, MenuLayout layout, params MenuSectionInput[] sections)
        => menu.Update("Свята вечеря", null, null, layout, sections, []);

    [Fact]
    public void Recipes_FollowSectionOrder_AndMayRepeatInDifferentDays()
    {
        var menu = Menu(MenuLayout.Days, new(null, [Kutia, Borshch]), new(null, [Borshch, Uzvar]));

        menu.Title.ShouldBe("Свята вечеря");
        menu.RecipeIds.SequenceEqual([Kutia, Borshch, Borshch, Uzvar]).ShouldBeTrue();
    }

    [Fact]
    public void Update_ReusesRowsByPosition()
    {
        var menu = Menu(MenuLayout.Sections, new("Закуска", [Kutia, Borshch]), new("Напій", [Uzvar]));
        var section = menu.Sections.First(s => s.Order == 0);
        var item = section.Items.First(i => i.Order == 0);

        Set(menu, MenuLayout.Sections, new MenuSectionInput("Перше", [Borshch]));

        menu.Sections.Single().ShouldBe(section);
        section.Title.ShouldBe("Перше");
        section.Items.Single().ShouldBe(item);
        item.RecipeId.ShouldBe(Borshch);
    }

    [Fact]
    public void SameRecipeTwiceInSection_Throws()
        => Should.Throw<DomainException>(() => Menu(MenuLayout.Days, new MenuSectionInput(null, [Borshch, Borshch])));

    [Fact]
    public void Limits_AreEnforced()
    {
        var many = Enumerable.Range(0, MenuConstraints.MaxItems + 1).Select(_ => Guid.NewGuid()).ToList();
        var sections = Enumerable.Range(0, MenuConstraints.MaxSections + 1).Select(_ => new MenuSectionInput("С", [])).ToArray();
        Should.Throw<DomainException>(() => Menu(MenuLayout.Sections, new MenuSectionInput("С", many)));
        Should.Throw<DomainException>(() => Menu(MenuLayout.Sections, sections));
    }

    [Fact]
    public void PublishProblems_DependOnLayout()
    {
        Menu(MenuLayout.Sections).GetPublishProblems().Count.ShouldBe(1);
        Menu(MenuLayout.Sections, new MenuSectionInput(null, [])).GetPublishProblems().Count.ShouldBe(2);
        // день без назви — це «День 1»
        Menu(MenuLayout.Days, new MenuSectionInput("  ", [Borshch])).GetPublishProblems().Count.ShouldBe(0);
    }

    [Fact]
    public void Publish_KeepsFirstDate_AndFreezesSlug()
    {
        var menu = Menu(MenuLayout.Days, new MenuSectionInput(null, [Borshch]));
        menu.Publish(Now);
        menu.Publish(Now.AddDays(1));

        menu.PublishedAt.ShouldBe(Now);
        Should.Throw<DomainException>(() => menu.ChangeSlug("inshyi"));
    }

    [Fact]
    public void Published_CannotGetEmptySection()
    {
        var menu = Menu(MenuLayout.Days, new MenuSectionInput(null, [Borshch]));
        menu.Publish(Now);
        Should.Throw<DomainException>(() => Set(menu, MenuLayout.Days, new MenuSectionInput(null, [])));
    }

    [Theory]
    [InlineData(30, 45, 75, false)]
    [InlineData(30, null, 30, true)]
    [InlineData(null, null, null, false)]
    public void CookingTime_IsSumOfDishes(int? first, int? second, int? total, bool isPartial)
        => CookingTime.Sum([first, second]).ShouldBe(new CookingTime(total, isPartial));
}
