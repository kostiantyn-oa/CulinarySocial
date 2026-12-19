using MediatR;

namespace CulinarySocial.Application.Features.Health;

public sealed record GetHealthQuery : IRequest<HealthResponse>;

public sealed record HealthResponse(string Status, DateTimeOffset ServerTimeUtc);

internal sealed class GetHealthQueryHandler(TimeProvider timeProvider)
    : IRequestHandler<GetHealthQuery, HealthResponse>
{
    public Task<HealthResponse> Handle(GetHealthQuery request, CancellationToken cancellationToken)
        => Task.FromResult(new HealthResponse("ok", timeProvider.GetUtcNow()));
}
