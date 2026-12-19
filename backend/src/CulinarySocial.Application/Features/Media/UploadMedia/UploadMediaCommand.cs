using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Media;
using CulinarySocial.Domain.Media;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Media.UploadMedia;

/// <param name="Length">Розмір файлу з multipart — для перевірки до читання</param>
public sealed record UploadMediaCommand(Stream Content, long Length) : IRequest<MediaResponse>;

public sealed class UploadMediaCommandValidator : AbstractValidator<UploadMediaCommand>
{
    public UploadMediaCommandValidator()
        => RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Файл порожній.")
            .LessThanOrEqualTo(MediaConstraints.MaxUploadBytes).WithMessage("Файл більший за 10 МБ.")
            .OverridePropertyName("file");
}

internal sealed class UploadMediaCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IImageProcessor imageProcessor,
    IFileStorage fileStorage,
    TimeProvider timeProvider)
    : IRequestHandler<UploadMediaCommand, MediaResponse>
{
    public async Task<MediaResponse> Handle(UploadMediaCommand request, CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId ?? throw new UnauthorizedException();

        using var buffer = new MemoryStream(capacity: (int)request.Length);
        await request.Content.CopyToAsync(buffer, cancellationToken);
        var processed = imageProcessor.Process(buffer.ToArray());

        var id = MediaFile.NewId();
        var path = MediaPaths.Create(id, timeProvider.GetUtcNow());

        using (var content = new MemoryStream(processed.Content, writable: false))
        {
            await fileStorage.SaveAsync(path, content, cancellationToken);
        }

        var media = new MediaFile(id, ownerId, path, processed.ContentType, processed.Content.LongLength, processed.Width, processed.Height);
        db.MediaFiles.Add(media);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // запис у БД не вдався — файл без запису нікому не потрібен
            await fileStorage.DeleteAsync(path, CancellationToken.None);
            throw;
        }

        return MediaResponse.From(media, fileStorage.GetPublicUrl(path));
    }
}
