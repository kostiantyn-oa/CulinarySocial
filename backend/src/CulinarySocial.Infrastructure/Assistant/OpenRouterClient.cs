using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Infrastructure.Assistant;

/// <summary>
/// OpenRouter: POST /chat/completions. HttpClient приходить готовий (адреса, таймаут) з IHttpClientFactory,
/// який повторно використовує з'єднання. Ключ додається лише до запиту й ніколи не пишеться в журнал.
/// </summary>
public sealed class OpenRouterClient(HttpClient http, IOptionsSnapshot<AssistantOptions> options) : IAiAssistantClient
{
    // З запасом: модель, що «думає», може витратити частину токенів на міркування ще до відповіді
    private const int MaxTokens = 8000;

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly AssistantOptions _options = options.Value;

    public bool IsMock => false;
    public string Model => _options.Model;

    public async Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new AiClientException(AiFailure.Misconfigured, "Не задано Assistant:ApiKey у user-secrets.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(BuildBody(prompt).ToJsonString(Json), Encoding.UTF8, "application/json");

        string body;
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw Failure((int)response.StatusCode, body);
            }
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiClientException(AiFailure.Unavailable, "OpenRouter не відповів вчасно.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new AiClientException(AiFailure.Unavailable, "Немає зв'язку з OpenRouter.", ex);
        }

        return Parse(body);
    }

    private JsonObject BuildBody(AiPrompt prompt)
    {
        var body = new JsonObject
        {
            ["messages"] = new JsonArray(
                Message("system", $"{prompt.Instructions}\nСхема відповіді (JSON Schema): {prompt.ResponseSchema}"),
                Message("user", UserContent(prompt))),
            ["max_tokens"] = MaxTokens,
            ["temperature"] = 0.4,
            ["reasoning"] = new JsonObject { ["effort"] = "low" },
        };

        // Кілька моделей: якщо перша недоступна, OpenRouter сам перейде на наступну в межах того самого запиту
        if (string.IsNullOrWhiteSpace(_options.FallbackModel))
        {
            body["model"] = _options.Model;
        }
        else
        {
            body["models"] = new JsonArray(_options.Model, _options.FallbackModel);
        }

        if (_options.UseStructuredOutputs)
        {
            body["response_format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["json_schema"] = new JsonObject
                {
                    ["name"] = "answer",
                    ["strict"] = true,
                    ["schema"] = JsonNode.Parse(prompt.ResponseSchema),
                },
            };
        }
        return body;

        // Фото йде в самому запиті (data URI): жодного тимчасового посилання на нього не існує
        static JsonNode UserContent(AiPrompt prompt) => prompt.Image is null
            ? prompt.Payload
            : new JsonArray(
                new JsonObject { ["type"] = "text", ["text"] = prompt.Payload },
                new JsonObject
                {
                    ["type"] = "image_url",
                    ["image_url"] = new JsonObject { ["url"] = $"data:{prompt.Image.ContentType};base64,{Convert.ToBase64String(prompt.Image.Content)}" },
                });

        static JsonObject Message(string role, JsonNode content) => new() { ["role"] = role, ["content"] = content };
    }

    private AiCompletion Parse(string body)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(body);
        }
        catch (JsonException ex)
        {
            throw new AiClientException(AiFailure.Unavailable, "OpenRouter повернув не JSON.", ex);
        }

        // Помилка під час генерації може прийти зі статусом 200 — у корені або в choices[0]
        var choice = (root?["choices"] as JsonArray)?.FirstOrDefault();
        if ((root?["error"] ?? choice?["error"]) is JsonObject error)
        {
            throw Failure(ReadInt(error["code"]) ?? 502, body);
        }

        // Порожній вміст — теж відповідь: її відхилить перевірка за схемою, і буде повторна спроба
        var content = choice?["message"]?["content"] is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;
        var model = root?["model"] is JsonValue name && name.TryGetValue<string>(out var used) ? used : _options.Model;
        return new AiCompletion(content, model, ReadInt(root?["usage"]?["total_tokens"]) ?? 0);
    }

    private static int? ReadInt(JsonNode? node) => node is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static AiClientException Failure(int status, string body)
    {
        var failure = (HttpStatusCode)status switch
        {
            HttpStatusCode.TooManyRequests => AiFailure.RateLimited,
            HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.PaymentRequired
                or HttpStatusCode.Forbidden or HttpStatusCode.NotFound => AiFailure.Misconfigured,
            _ => AiFailure.Unavailable,
        };
        // Тіло помилки корисне для журналу (наприклад, «No endpoints found»), але обрізаємо
        return new AiClientException(failure, $"OpenRouter: {status}. {(body.Length > 500 ? body[..500] : body)}");
    }
}
