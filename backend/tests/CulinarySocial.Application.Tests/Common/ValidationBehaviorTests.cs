using CulinarySocial.Application.Common.Behaviors;
using FluentValidation;
using MediatR;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class ValidationBehaviorTests
{
    public sealed record TestRequest(string Title) : IRequest<string>;

    public sealed class TestRequestValidator : AbstractValidator<TestRequest>
    {
        public TestRequestValidator() => RuleFor(x => x.Title).NotEmpty();
    }

    private static readonly RequestHandlerDelegate<string> Next = _ => Task.FromResult("handled");

    [Fact]
    public async Task Handle_ValidRequest_CallsNext()
    {
        var behavior = new ValidationBehavior<TestRequest, string>([new TestRequestValidator()]);

        var result = await behavior.Handle(new TestRequest("Борщ"), Next, CancellationToken.None);

        result.ShouldBe("handled");
    }

    [Fact]
    public async Task Handle_InvalidRequest_ThrowsValidationExceptionAndSkipsHandler()
    {
        var handlerCalled = false;
        RequestHandlerDelegate<string> next = _ => { handlerCalled = true; return Task.FromResult("handled"); };
        var behavior = new ValidationBehavior<TestRequest, string>([new TestRequestValidator()]);

        var exception = await Should.ThrowAsync<ValidationException>(
            () => behavior.Handle(new TestRequest(""), next, CancellationToken.None));

        exception.Errors.ShouldContain(e => e.PropertyName == nameof(TestRequest.Title));
        handlerCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoValidators_CallsNext()
    {
        var behavior = new ValidationBehavior<TestRequest, string>([]);

        var result = await behavior.Handle(new TestRequest(""), Next, CancellationToken.None);

        result.ShouldBe("handled");
    }
}
