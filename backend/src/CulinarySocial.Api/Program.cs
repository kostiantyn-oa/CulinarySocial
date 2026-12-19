using System.Text.Json.Serialization;
using CulinarySocial.Api.Middleware;
using CulinarySocial.Application;

var builder = WebApplication.CreateBuilder(args);

// Шари застосунку. Ключ MediatR — з user-secrets (необов'язковий для розробки)
builder.Services.AddApplication(builder.Configuration["MediatR:LicenseKey"]);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // enum-и в JSON рядками ("Easy"), а не числами — зручніше для фронтенду
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Усі помилки — у форматі ProblemDetails (RFC 9457)
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 без тіла теж стають ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "CulinarySocial API");
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
