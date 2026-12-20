using CulinarySocial.Application.Features.Recipes.Common;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Recipes;

public sealed class RecipeSlugGeneratorTests
{
    [Theory]
    [InlineData("Борщ полтавський", "borshch-poltavskyi")]
    [InlineData("!!!", "recipe")]
    public void CreateBase(string title, string expected) => RecipeSlugGenerator.CreateBase(title).ShouldBe(expected);

    [Theory]
    [InlineData("borshch-poltavskyi", "Борщ полтавський", true)]
    [InlineData("borshch-poltavskyi-3", "Борщ полтавський", true)]   // суфікс через зайнятість — лишаємо
    [InlineData("borshch-poltavskyi-zelenyi", "Борщ полтавський", false)]
    [InlineData("mlyntsi", "Борщ полтавський", false)]                 // назву змінили — slug оновиться
    public void MatchesTitle(string slug, string title, bool expected)
        => RecipeSlugGenerator.MatchesTitle(slug, title).ShouldBe(expected);
}
