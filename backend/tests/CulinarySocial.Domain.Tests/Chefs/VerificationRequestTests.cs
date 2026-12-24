using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Common;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Chefs;

public sealed class VerificationRequestTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly string Story = new('а', VerificationConstraints.TextMinLength);

    private static VerificationRequest NewRequest(string? text = null, string[]? links = null)
        => VerificationRequest.Create(Guid.CreateVersion7(), text ?? Story, links ?? [], []);

    [Fact]
    public void ShortStory_Fails() => Should.Throw<DomainException>(() => NewRequest("Я кухар"));

    [Fact]
    public void BadLink_Fails() => Should.Throw<DomainException>(() => NewRequest(links: ["javascript:alert(1)"]));

    [Fact]
    public void Links_AreTrimmed_EmptySkipped()
        => NewRequest(links: [" https://a.ua ", "", "https://a.ua"]).Links.ShouldHaveSingleItem().ShouldBe("https://a.ua");

    [Fact]
    public void Reject_NeedsReason_AndOpensRetryIn30Days()
    {
        var request = NewRequest();
        Should.Throw<DomainException>(() => request.Reject(Guid.CreateVersion7(), " ", Now));
        request.Reject(Guid.CreateVersion7(), "Замало рецептів", Now);
        request.Status.ShouldBe(VerificationStatus.Rejected);
        request.RetryAt.ShouldBe(Now.AddDays(30));
    }

    [Fact]
    public void Review_OnlyOnce()
    {
        var request = NewRequest();
        request.Approve(Guid.CreateVersion7(), null, Now);
        (request.RetryAt is null).ShouldBeTrue();
        Should.Throw<DomainException>(() => request.Reject(Guid.CreateVersion7(), "Передумав", Now));
    }
}
