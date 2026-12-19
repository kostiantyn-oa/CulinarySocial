using CulinarySocial.Application.Features.Auth.Google;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Auth;

public sealed class UserNameGeneratorTests
{
    [Theory]
    [InlineData("Олена Коваль", "olena_koval")]
    [InlineData("Костянтин Рижиков", "kostiantyn_ryzhykov")]
    [InlineData("John Smith", "john_smith")]
    [InlineData("Jean-Pierre Lefèvre", "jean_pierre_lefevre")]
    public void CreateBase_TransliteratesName(string name, string expected)
        => UserNameGenerator.CreateBase(name).ShouldBe(expected);

    [Fact]
    public void CreateBase_Null_ReturnsNull() => UserNameGenerator.CreateBase(null).ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Я")]       // замало символів: «ya»
    [InlineData("李小龙")]  // немає латинських відповідників
    [InlineData("Admin")]   // зарезервоване
    public void CreateBase_Unusable_ReturnsNull(string name)
        => UserNameGenerator.CreateBase(name).ShouldBeNull();

    [Fact]
    public void CreateBase_LongName_IsTruncatedToMaxLength()
    {
        var result = UserNameGenerator.CreateBase("Олександра-Анастасія Костянтинівна Багатопризвищенко") ?? string.Empty;

        result.ShouldNotBeEmpty();
        result.Length.ShouldBeLessThanOrEqualTo(UserConstraints.UserNameMaxLength);
        UserNameRules.IsValidFormat(result).ShouldBeTrue();
    }

    [Fact]
    public void RandomFallback_IsValidUserName()
    {
        var result = UserNameGenerator.RandomFallback();

        result.ShouldStartWith("user");
        result.Length.ShouldBe(10);
        UserNameRules.IsValidFormat(result).ShouldBeTrue();
    }
}
