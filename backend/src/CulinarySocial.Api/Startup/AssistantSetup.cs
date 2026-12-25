using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Infrastructure.Assistant;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Api.Startup;

internal static class AssistantSetup
{
    /// <summary>
    /// Culinary Assistant: справжній клієнт або mock — за Assistant:Provider. Вибір робиться на кожен запит,
    /// тож зміна в адмінці чи appsettings діє без перезапуску, а бізнес-логіка про нього не знає.
    /// </summary>
    public static void AddAssistant(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<AssistantOptions>().Bind(builder.Configuration.GetSection(AssistantOptions.SectionName));

        builder.Services.AddHttpClient<OpenRouterClient>((sp, http) =>
        {
            var options = sp.GetRequiredService<IOptionsMonitor<AssistantOptions>>().CurrentValue;
            http.BaseAddress = new Uri(options.BaseUrl);
            http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        builder.Services.AddSingleton<FakeAiAssistantClient>();
        builder.Services.AddScoped<IAiAssistantClient>(sp =>
            sp.GetRequiredService<IOptionsSnapshot<AssistantOptions>>().Value.Provider == AssistantProvider.OpenRouter
                ? sp.GetRequiredService<OpenRouterClient>()
                : sp.GetRequiredService<FakeAiAssistantClient>());
    }
}
