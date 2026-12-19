using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Media.DeleteMedia;

public sealed record DeleteMediaCommand(Guid Id) : IRequest;

/// <summary>Видалити може власник файлу або модератор. Якщо це був аватар — він обнуляється (FK SET NULL).</summary>
internal sealed class DeleteMediaCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IFileStorage fileStorage)
    : IRequestHandler<DeleteMediaCommand>
{
    public async Task Handle(DeleteMediaCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var media = await db.MediaFiles.FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Файл", request.Id);

        if (media.OwnerId != userId && !currentUser.IsInRole(Role.Moderator) && !currentUser.IsInRole(Role.Admin))
        {
            throw new ForbiddenAccessException("Видалити файл може лише його власник.");
        }

        db.MediaFiles.Remove(media);
        await db.SaveChangesAsync(cancellationToken);
        await fileStorage.DeleteAsync(media.Path, cancellationToken);
    }
}
