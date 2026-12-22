using System.Text.Json;
using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CulinarySocial.Api.Middleware;

/// <summary>
/// Перетворює винятки на ProblemDetails. Помилки валідації — 400 зі списком помилок по полях,
/// порушення доменних правил — 400 з поясненням.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem = exception switch
        {
            ValidationException validation => new ValidationProblemDetails(GroupErrors(validation))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Помилка валідації даних.",
            },
            // Kestrel: тіло запиту завелике (413) або пошкоджений multipart
            BadHttpRequestException badRequest => Create(
                badRequest.StatusCode,
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "Файл завеликий (максимум 10 МБ)." : "Некоректний запит.",
                null),
            DomainException domain => Create(StatusCodes.Status400BadRequest, "Неприпустима дія.", domain.Message),
            UnauthorizedException unauthorized => Create(StatusCodes.Status401Unauthorized, "Потрібна автентифікація.", unauthorized.Message),
            NotFoundException notFound => Create(StatusCodes.Status404NotFound, "Не знайдено.", notFound.Message),
            ForbiddenAccessException forbidden => Create(StatusCodes.Status403Forbidden, "Доступ заборонено.", forbidden.Message),
            // Видалений акаунт можна відновити: код і дата — для діалогу «Відновити акаунт?»
            AccountDeactivatedException deactivated => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Акаунт видалено.",
                Detail = deactivated.Message,
                Extensions = { ["code"] = AccountDeactivatedException.Code, ["restoreUntil"] = deactivated.RestoreUntil },
            },
            // Помічник не може відповісти: код — щоб фронтенд відрізняв ліміт від збою
            AssistantException assistant => new ProblemDetails
            {
                Status = assistant.Error switch
                {
                    AssistantError.UserLimit or AssistantError.ServiceLimit => StatusCodes.Status429TooManyRequests,
                    AssistantError.InvalidResponse => StatusCodes.Status502BadGateway,
                    _ => StatusCodes.Status503ServiceUnavailable,
                },
                Title = "Culinary Assistant не відповів.",
                Detail = assistant.Message,
                Extensions = { ["code"] = assistant.Error.ToString(), ["availableAt"] = assistant.AvailableAt },
            },
            ConflictException conflict => Create(StatusCodes.Status409Conflict, "Конфлікт даних.", conflict.Message),
            _ => Create(StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера.", null),
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Необроблений виняток: {Message}", exception.Message);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails Create(int status, string title, string? detail)
        => new() { Status = status, Title = title, Detail = detail };

    // Ключі в camelCase, як у JSON: "Ingredients[0].Amount" -> "ingredients[0].amount"
    private static Dictionary<string, string[]> GroupErrors(ValidationException exception)
        => exception.Errors
            .GroupBy(e => ToCamelCasePath(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

    private static string ToCamelCasePath(string propertyName)
        => string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
