using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Users;

public sealed class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IsActive_BeforeExpiryAndNotRevoked_True()
    {
        var token = new RefreshToken(Guid.CreateVersion7(), "hash", Now.AddDays(14));

        token.IsActive(Now).ShouldBeTrue();
        token.IsActive(Now.AddDays(14)).ShouldBeFalse();
    }

    [Fact]
    public void Revoke_KeepsFirstRevocationAndReplacement()
    {
        var token = new RefreshToken(Guid.CreateVersion7(), "hash", Now.AddDays(14));
        var replacement = Guid.CreateVersion7();

        token.Revoke(Now, replacement);
        token.Revoke(Now.AddMinutes(5), Guid.CreateVersion7());

        token.IsActive(Now).ShouldBeFalse();
        token.RevokedAt.ShouldBe(Now);
        token.ReplacedByTokenId.ShouldBe(replacement);
    }
}
