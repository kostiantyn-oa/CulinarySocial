using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Assistant;

/// <summary>GET /api/assistant/quota</summary>
public sealed record GetAssistantQuotaQuery : IRequest<AssistantQuotaDto>;

internal sealed class GetAssistantQuotaQueryHandler(ICurrentUser currentUser, AssistantQuota quota)
    : IRequestHandler<GetAssistantQuotaQuery, AssistantQuotaDto>
{
    public Task<AssistantQuotaDto> Handle(GetAssistantQuotaQuery request, CancellationToken cancellationToken)
        => quota.GetAsync(currentUser.UserId ?? throw new UnauthorizedException(), cancellationToken);
}

/// <summary>POST /api/assistant/feedback — «корисно / некорисно»; повторна оцінка замінює попередню.</summary>
public sealed record SendAssistantFeedbackCommand(Guid RequestId, bool IsPositive) : IRequest;

internal sealed class SendAssistantFeedbackCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<SendAssistantFeedbackCommand>
{
    public async Task Handle(SendAssistantFeedbackCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        // оцінити можна лише власний запит
        if (!await db.AiRequestLogs.AnyAsync(l => l.Id == request.RequestId && l.UserId == me, cancellationToken))
        {
            throw new NotFoundException("Відповідь помічника не знайдено.");
        }

        var feedback = await db.AiFeedbacks.FirstOrDefaultAsync(f => f.AiRequestLogId == request.RequestId && f.UserId == me, cancellationToken);
        if (feedback is null)
        {
            db.AiFeedbacks.Add(new AiFeedback(request.RequestId, me, request.IsPositive));
        }
        else
        {
            feedback.Change(request.IsPositive);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Фонове прибирання застарілих відповідей (раз на годину).</summary>
public sealed record DeleteExpiredAiCacheCommand : IRequest<int>;

internal sealed class DeleteExpiredAiCacheCommandHandler(IApplicationDbContext db, TimeProvider timeProvider)
    : IRequestHandler<DeleteExpiredAiCacheCommand, int>
{
    public Task<int> Handle(DeleteExpiredAiCacheCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return db.AiResponseCaches.Where(c => c.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
    }
}
