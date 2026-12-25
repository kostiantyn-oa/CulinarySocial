using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Media;
using CulinarySocial.Domain.Chefs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Verification;

/// <summary>
/// Фонова задача (раз на годину): фото дипломів — особисті документи, і потрібні вони лише для рішення.
/// Через 30 днів після нього видаляються; сама заявка з текстом і рішенням лишається.
/// </summary>
/// <returns>Скільки фото видалено</returns>
public sealed record DeleteOldVerificationPhotosCommand(int BatchSize = 100) : IRequest<int>;

internal sealed class DeleteOldVerificationPhotosCommandHandler(IApplicationDbContext db, MediaCleaner cleaner, TimeProvider timeProvider)
    : IRequestHandler<DeleteOldVerificationPhotosCommand, int>
{
    public async Task<int> Handle(DeleteOldVerificationPhotosCommand request, CancellationToken cancellationToken)
    {
        var threshold = timeProvider.GetUtcNow().AddDays(-VerificationConstraints.PhotosRetentionDays);
        var mediaIds = await db.VerificationRequests
            .Where(r => r.Status != VerificationStatus.Pending && r.ReviewedAt < threshold)
            .SelectMany(r => r.Photos)
            .Select(p => p.MediaId)
            .Take(request.BatchSize)
            .ToListAsync(cancellationToken);

        // Рядок фото в заявці зникає разом із файлом: зовнішній ключ із каскадом
        var paths = await cleaner.RemoveAsync(mediaIds, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await cleaner.DeleteFilesAsync(paths, cancellationToken);
        return paths.Count;
    }
}
