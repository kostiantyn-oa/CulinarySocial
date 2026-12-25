using System.Text.RegularExpressions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Settings;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Admin;

/// <param name="UseMock">Готові відповіді замість ШІ</param>
/// <param name="FallbackModel">Резервна модель — лише для довідки, задається в appsettings.json</param>
/// <param name="HasApiKey">Чи задано ключ OpenRouter у user-secrets; сам ключ сервер нікому не віддає</param>
public sealed record AiSettingsDto(
    bool Enabled, bool UseMock, string Model, int UserDailyLimit, int GlobalDailyLimit, string FallbackModel, bool HasApiKey);

/// <summary>GET /api/admin/ai-settings</summary>
public sealed record GetAiSettingsQuery : IRequest<AiSettingsDto>;

/// <summary>PUT /api/admin/ai-settings — діє одразу, без перезапуску.</summary>
public sealed record UpdateAiSettingsCommand(bool Enabled, bool UseMock, string Model, int UserDailyLimit, int GlobalDailyLimit) : IRequest<AiSettingsDto>;

public sealed partial class UpdateAiSettingsCommandValidator : AbstractValidator<UpdateAiSettingsCommand>
{
    public const int MaxLimit = 1000;

    public UpdateAiSettingsCommandValidator()
    {
        RuleFor(x => x.Model)
            .Must(m => m is not null && m.Trim().Length <= AiRequestLog.ModelMaxLength && ModelId().IsMatch(m.Trim()))
            .WithMessage("ID моделі має вигляд «автор/модель:free», як на сторінці моделі в OpenRouter.");
        RuleFor(x => x.UserDailyLimit).InclusiveBetween(1, MaxLimit).WithMessage($"Від 1 до {MaxLimit}.");
        RuleFor(x => x.GlobalDailyLimit).InclusiveBetween(1, MaxLimit).WithMessage($"Від 1 до {MaxLimit}.");
    }

    [GeneratedRegex(@"^[a-z0-9~][a-z0-9._~-]*/[a-z0-9][a-z0-9._-]*(:[a-z0-9-]+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex ModelId();
}

internal sealed class AiSettingsHandler(IApplicationDbContext db, IOptionsSnapshot<AssistantOptions> options, AssistantOverridesStore store)
    : IRequestHandler<GetAiSettingsQuery, AiSettingsDto>, IRequestHandler<UpdateAiSettingsCommand, AiSettingsDto>
{
    public Task<AiSettingsDto> Handle(GetAiSettingsQuery request, CancellationToken cancellationToken)
    {
        var current = options.Value;
        return Task.FromResult(ToDto(current.Enabled, current.Provider == AssistantProvider.Fake, current.Model, current.UserDailyLimit, current.GlobalDailyLimit));
    }

    public async Task<AiSettingsDto> Handle(UpdateAiSettingsCommand request, CancellationToken cancellationToken)
    {
        if (!request.UseMock && !HasApiKey)
        {
            throw new Common.Exceptions.ConflictException("Ключ OpenRouter не задано: додайте Assistant:ApiKey в user-secrets або лишіть тестовий режим.");
        }

        var model = request.Model.Trim();
        var overrides = new AssistantOverrides(
            request.Enabled, request.UseMock ? AssistantProvider.Fake : AssistantProvider.OpenRouter, model, request.UserDailyLimit, request.GlobalDailyLimit);

        var saved = await db.SystemSettings.ToDictionaryAsync(s => s.Key, cancellationToken);
        foreach (var (key, value) in overrides.ToSettings())
        {
            if (saved.TryGetValue(key, out var setting))
            {
                setting.Change(value);
            }
            else
            {
                db.SystemSettings.Add(new SystemSetting(key, value));
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        store.Set(overrides); // лише після успішного збереження: пам'ять не має розійтися з БД

        return ToDto(request.Enabled, request.UseMock, model, request.UserDailyLimit, request.GlobalDailyLimit);
    }

    private bool HasApiKey => !string.IsNullOrWhiteSpace(options.Value.ApiKey);

    private AiSettingsDto ToDto(bool enabled, bool useMock, string model, int userLimit, int globalLimit)
        => new(enabled, useMock, model, userLimit, globalLimit, options.Value.FallbackModel, HasApiKey);
}
