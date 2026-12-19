using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Users;

public sealed class UserNameRulesTests
{
    [Theory]
    [InlineData("olena")]
    [InlineData("olena_chef")]
    [InlineData("o.kovalenko")]
    [InlineData("chef2026")]
    [InlineData("abc")]
    public void IsValidFormat_Valid(string userName) => UserNameRules.IsValidFormat(userName).ShouldBeTrue();

    [Theory]
    [InlineData("ab")]                              // закороткий
    [InlineData("a234567890123456789012345678901")] // 31 символ
    [InlineData("Olena")]                           // великі літери (нормалізуються до перевірки)
    [InlineData("олена")]                           // кирилиця
    [InlineData("_olena")]                          // починається з «_»
    [InlineData("olena.")]                          // закінчується крапкою
    [InlineData("o..lena")]                         // дві крапки поспіль
    [InlineData("ole na")]                          // пробіл
    public void IsValidFormat_Invalid(string userName) => UserNameRules.IsValidFormat(userName).ShouldBeFalse();

    [Fact]
    public void IsReserved_RouteWords() => UserNameRules.IsReserved("admin").ShouldBeTrue();
}
