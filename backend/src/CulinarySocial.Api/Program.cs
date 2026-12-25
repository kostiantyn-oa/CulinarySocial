using System.Text.Json.Serialization;
using CulinarySocial.Api.Auth;
using CulinarySocial.Api.Middleware;
using CulinarySocial.Api.Startup;
using CulinarySocial.Application;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Infrastructure;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Не задано ConnectionStrings:Default. Додайте його в user-secrets (див. крок 2.1).");

// Шари застосунку. Ключ MediatR — з user-secrets (необов'язковий для розробки)
builder.Services.AddApplication(builder.Configuration["MediatR:LicenseKey"]);
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddOptions<AppOptions>().Bind(builder.Configuration.GetSection(AppOptions.SectionName));
builder.Services.AddOptions<GoogleOptions>().Bind(builder.Configuration.GetSection(GoogleOptions.SectionName));
builder.AddFileStorageOptions();
builder.AddAssistant(); // Culinary Assistant: OpenRouter або mock

// Автентифікація (JWT) і політики ролей
builder.AddJwtAuthentication();
builder.Services.AddAppPolicies();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

// Обмеження частоти запитів (вбудоване в ASP.NET Core): вхід, реєстрація, оновлення сесії
builder.Services.AddAppRateLimiting();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // enum-и в JSON рядками ("Easy"), а не числами — зручніше для фронтенду
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Усі помилки — у форматі ProblemDetails (RFC 9457)
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHostedService<AccountCleanupService>(); // акаунти через 30 днів після видалення, застарілий кеш ШІ

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Кнопка «Authorize» у Swagger: вставляєте access token — і він додається до запитів
    options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access token (JWT) без префікса «Bearer».",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = [],
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // 401/403/404 без тіла теж стають ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "CulinarySocial API");
}

app.UseHttpsRedirection();
app.UseUploadsStaticFiles(); // /uploads/… — завантажені зображення
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

await app.SeedDictionariesAsync();
await app.EnsureAdminRolesAsync();
await app.LoadSystemSettingsAsync(); // налаштування помічника з адмінки
await app.BackfillRecipeStatsAsync();

// dotnet run … -- --seed-demo: наповнити БД демо-даними й завершити роботу
if (DemoDataInitializer.IsRequested(args))
{
    await app.SeedDemoDataAsync(args);
    return;
}

await app.RunAsync();
