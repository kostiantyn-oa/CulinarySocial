using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using MediatR;

namespace CulinarySocial.Application.Features.Adaptations;

/// <summary>GET /api/me/adaptations — мої версії, новіші першими; recipeId — лише для одного рецепта.</summary>
public sealed record GetMyAdaptationsQuery(Guid? RecipeId) : IRequest<IReadOnlyList<AdaptationSummaryDto>>;

internal sealed class GetMyAdaptationsQueryHandler(ICurrentUser currentUser, AdaptationReader reader)
    : IRequestHandler<GetMyAdaptationsQuery, IReadOnlyList<AdaptationSummaryDto>>
{
    public Task<IReadOnlyList<AdaptationSummaryDto>> Handle(GetMyAdaptationsQuery request, CancellationToken cancellationToken)
        => reader.ListAsync(currentUser.UserId ?? throw new UnauthorizedException(), request.RecipeId, cancellationToken);
}

/// <summary>GET /api/adaptations/{id} — лише власник.</summary>
public sealed record GetAdaptationQuery(Guid Id) : IRequest<AdaptationDetailDto>;

internal sealed class GetAdaptationQueryHandler(ICurrentUser currentUser, AdaptationReader reader)
    : IRequestHandler<GetAdaptationQuery, AdaptationDetailDto>
{
    public async Task<AdaptationDetailDto> Handle(GetAdaptationQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        return await reader.BuildAsync(await reader.GetOwnedAsync(request.Id, me, cancellationToken), cancellationToken);
    }
}
