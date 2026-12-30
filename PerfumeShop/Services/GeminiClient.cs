using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PerfumeShop.Services;

// What we ask Gemini to answer with (it must follow this JSON shape, see ResponseSchema below)
public record AiAnswer(
    [property: JsonPropertyName("reply")] string Reply,
    [property: JsonPropertyName("intent")] string Intent,          // search | compare | question | add_to_cart | recommend | other
    [property: JsonPropertyName("productIds")] List<int> ProductIds,
    [property: JsonPropertyName("noMatch")] bool NoMatch,
    [property: JsonPropertyName("quantity")] int Quantity = 1);   // only for add_to_cart

public class AiUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

// Talks to the Google Gemini REST API from the server. The browser never sees the key:
// it is read from User Secrets (Gemini:ApiKey) and sent in the x-goog-api-key header.
public class GeminiClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public GeminiClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    private static readonly object ResponseSchema = new
    {
        type = "OBJECT",
        properties = new
        {
            reply = new { type = "STRING" },
            intent = new { type = "STRING", @enum = new[] { "search", "compare", "question", "add_to_cart", "recommend", "other" } },
            productIds = new { type = "ARRAY", items = new { type = "INTEGER" } },
            noMatch = new { type = "BOOLEAN" },
            quantity = new { type = "INTEGER" },
        },
        required = new[] { "reply", "intent", "productIds", "noMatch" },
    };

    public async Task<AiAnswer> AskAsync(string systemPrompt, IEnumerable<(string Role, string Text)> turns, CancellationToken ct)
    {
        if (_config.GetValue<bool>("Gemini:SimulateFailure"))
            throw new AiUnavailableException("simulated failure (Gemini:SimulateFailure is on)");
        var key = _config["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) throw new AiUnavailableException("Gemini:ApiKey is missing from User Secrets");
        var model = _config["Gemini:Model"] ?? "gemini-3.5-flash-lite";

        var body = new
        {
            systemInstruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = turns.Select(t => new { role = t.Role, parts = new[] { new { text = t.Text } } }),
            generationConfig = new { temperature = 0.3, responseMimeType = "application/json", responseSchema = ResponseSchema },
        };

        HttpResponseMessage response;
        try
        {
            response = await SendOnceAsync();
            // 503 = Gemini busy, 429 = too many requests on the free tier: both are usually gone a second later, so try once more
            if ((int)response.StatusCode is 503 or 429)
            {
                response.Dispose();
                await Task.Delay(1000, ct);
                response = await SendOnceAsync();
            }
        }
        catch (TaskCanceledException e) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException("Gemini did not answer in time", e);   // HttpClient.Timeout ran out
        }
        catch (HttpRequestException e)
        {
            throw new AiUnavailableException("Could not reach Gemini", e);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new AiUnavailableException($"Gemini answered HTTP {(int)response.StatusCode}");

            // Gemini wraps our JSON as text: candidates[0].content.parts[0].text
            try
            {
                using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                var answer = JsonSerializer.Deserialize<AiAnswer>(text ?? "null");
                // a field Gemini left out arrives as null
                if (string.IsNullOrWhiteSpace(answer?.Reply) || answer.Intent == null || answer.ProductIds == null)
                    throw new JsonException("incomplete answer");
                return answer;
            }
            catch (Exception e) when (e is KeyNotFoundException or IndexOutOfRangeException or JsonException or InvalidOperationException)
            {
                throw new AiUnavailableException("Gemini sent an answer we could not read", e);
            }
        }

        // a request message can only be sent once, so the retry builds a fresh one
        Task<HttpResponseMessage> SendOnceAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"v1beta/models/{model}:generateContent") { Content = JsonContent.Create(body) };
            request.Headers.Add("x-goog-api-key", key);
            return _http.SendAsync(request, ct);
        }
    }
}
