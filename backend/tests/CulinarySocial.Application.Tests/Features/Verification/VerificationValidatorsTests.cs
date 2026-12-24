using CulinarySocial.Application.Features.Verification;
using FluentValidation.TestHelper;

namespace CulinarySocial.Application.Tests.Features.Verification;

public sealed class VerificationValidatorsTests
{
    private static SubmitVerificationCommand Submit(int length = 60, params string[] links) => new(new string('а', length), links, []);

    [Fact]
    public void Submit_Valid() => new SubmitVerificationCommandValidator().TestValidate(Submit(60, "https://a.ua", "")).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Submit_ShortStory() => new SubmitVerificationCommandValidator().TestValidate(Submit(10)).ShouldHaveValidationErrorFor(x => x.Text);

    [Fact]
    public void Submit_BadLink() => new SubmitVerificationCommandValidator().TestValidate(Submit(60, "не посилання")).ShouldHaveValidationErrorFor("Links[0]");

    [Fact]
    public void Reject_NeedsComment()
        => new RejectVerificationCommandValidator().TestValidate(new RejectVerificationCommand(Guid.CreateVersion7(), "")).ShouldHaveValidationErrorFor(x => x.Comment);
}
