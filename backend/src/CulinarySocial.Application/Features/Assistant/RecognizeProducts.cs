using System.Security.Cryptography;
using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Media;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Assistant;

internal sealed record ProductsAnswer(IReadOnlyList<string?>? Products);

// ---------- Вільний текст ----------

/// <summary>
/// POST /api/assistant/parse-ingredients — «пів пачки масла, кілька яєць і сир» → продукти з довідника.
/// Простий перелік через кому розбирає код; ШІ потрібен лише для живої мови.
/// </summary>
public sealed record ParseIngredientsCommand(string Text) : IRequest<RecognizedProductsDto>;

public sealed class ParseIngredientsCommandValidator : AbstractValidator<ParseIngredientsCommand>
{
    public const int MaxLength = 500;

    public ParseIngredientsCommandValidator()
        => RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Напишіть, які продукти у вас є.")
            .MaximumLength(MaxLength).WithMessage($"Не більше {MaxLength} символів.");
}

internal sealed class ParseIngredientsCommandHandler(ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<ParseIngredientsCommand, RecognizedProductsDto>
{
    public async Task<RecognizedProductsDto> Handle(ParseIngredientsCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var text = request.Text.Trim();
        var catalog = await context.LoadCatalogAsync(cancellationToken);
        if (ProductRecognizer.TryReadList(text, catalog) is { } list)
        {
            return ProductRecognizer.ToDto(null, list, []);
        }

        var prompt = new AiPrompt(
            AiRequestType.ParseIngredients,
            Prompts.ParseIngredients,
            AiJson.Write(new { Text = text, Products = catalog.Products.Select(p => p.Name) }),
            Prompts.ProductsSchema);
        var answer = await runner.RunAsync<ProductsAnswer>(me, prompt, text.ToLowerInvariant(), a => a.Products is not null, cancellationToken);

        var (products, unknown) = ProductRecognizer.Match(answer.Value.Products!, catalog);
        return ProductRecognizer.ToDto(answer.Meta, products, unknown);
    }
}

// ---------- Фото холодильника ----------

/// <summary>
/// POST /api/assistant/recognize-photo. Фото не зберігається ні на диску, ні в БД: перевіряється, зменшується,
/// втрачає метадані (GPS) і йде лише в запит до ШІ. Пошук — після підтвердження списку користувачем.
/// </summary>
/// <param name="Length">Розмір файлу з multipart — для перевірки до читання</param>
public sealed record RecognizePhotoCommand(Stream Content, long Length) : IRequest<RecognizedProductsDto>;

public sealed class RecognizePhotoCommandValidator : AbstractValidator<RecognizePhotoCommand>
{
    public RecognizePhotoCommandValidator()
        => RuleFor(x => x.Length)
            .GreaterThan(0).WithMessage("Файл порожній.")
            .LessThanOrEqualTo(MediaConstraints.MaxUploadBytes).WithMessage("Файл більший за 10 МБ.")
            .OverridePropertyName("file");
}

internal sealed class RecognizePhotoCommandHandler(
    ICurrentUser currentUser, IImageProcessor imageProcessor, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<RecognizePhotoCommand, RecognizedProductsDto>
{
    /// <summary>Для розпізнавання досить меншого фото: швидше й дешевше в токенах</summary>
    private const int PhotoDimension = 1280;

    public async Task<RecognizedProductsDto> Handle(RecognizePhotoCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        using var buffer = new MemoryStream(capacity: (int)request.Length);
        await request.Content.CopyToAsync(buffer, cancellationToken);
        var original = buffer.ToArray();
        var photo = imageProcessor.Process(original, PhotoDimension);

        var catalog = await context.LoadCatalogAsync(cancellationToken);
        var prompt = new AiPrompt(
            AiRequestType.RecognizePhoto,
            Prompts.RecognizePhoto,
            AiJson.Write(new { Products = catalog.Products.Select(p => p.Name) }),
            Prompts.ProductsSchema,
            new AiImage(photo.Content, photo.ContentType));
        // ключ — хеш самого файлу: те саме фото вдруге не витрачає запит
        var answer = await runner.RunAsync<ProductsAnswer>(
            me, prompt, Convert.ToHexStringLower(SHA256.HashData(original)), a => a.Products is not null, cancellationToken);

        var (products, unknown) = ProductRecognizer.Match(answer.Value.Products!, catalog);
        return ProductRecognizer.ToDto(answer.Meta, products, unknown);
    }
}
