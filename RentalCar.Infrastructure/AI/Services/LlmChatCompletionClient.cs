using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace RentalCar.Infrastructure.AI.Services;

public sealed record LlmChatRequest(
    string BaseUrl,
    string ApiKey,
    string Model,
    IReadOnlyList<(string Role, string Content)> Messages,
    double Temperature = 0.3,
    string? SiteUrl = null,
    string? AppName = null);

public sealed record LlmChatResponse(
    bool Success,
    string? Content,
    int? PromptTokens,
    int? CompletionTokens,
    int LatencyMs,
    string? Error,
    int? HttpStatus);

public sealed class LlmChatCompletionClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<LlmChatCompletionClient> _logger;

    public LlmChatCompletionClient(IHttpClientFactory httpClientFactory, ILogger<LlmChatCompletionClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<(int StatusCode, string Body)> PostPayloadAsync(
        string baseUrl,
        string apiKey,
        string jsonPayload,
        string? siteUrl,
        string? appName,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        using var client = CreateClient(timeoutSeconds);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/chat/completions");
        var trimmedKey = apiKey.Trim();
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", trimmedKey);
        if (!string.IsNullOrWhiteSpace(siteUrl))
            httpRequest.Headers.TryAddWithoutValidation("HTTP-Referer", siteUrl);
        if (!string.IsNullOrWhiteSpace(appName))
            httpRequest.Headers.TryAddWithoutValidation("X-Title", appName);
        httpRequest.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return ((int)response.StatusCode, body);
    }

    public async Task<LlmChatResponse> CompleteAsync(LlmChatRequest request, int timeoutSeconds, CancellationToken cancellationToken)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var payload = new
            {
                model = request.Model,
                temperature = request.Temperature,
                messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
            };

            using var client = CreateClient(timeoutSeconds);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{request.BaseUrl.TrimEnd('/')}/chat/completions");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey.Trim());
            if (!string.IsNullOrWhiteSpace(request.SiteUrl))
                httpRequest.Headers.TryAddWithoutValidation("HTTP-Referer", request.SiteUrl);
            if (!string.IsNullOrWhiteSpace(request.AppName))
                httpRequest.Headers.TryAddWithoutValidation("X-Title", request.AppName);

            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(httpRequest, cancellationToken);
            sw.Stop();
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var err = TryReadError(body) ?? $"HTTP {(int)response.StatusCode}";
                return new LlmChatResponse(false, null, null, null, (int)sw.ElapsedMilliseconds, err, (int)response.StatusCode);
            }

            using var doc = JsonDocument.Parse(body);
            var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            int? prompt = null, completion = null;
            if (doc.RootElement.TryGetProperty("usage", out var usage))
            {
                if (usage.TryGetProperty("prompt_tokens", out var pt)) prompt = pt.GetInt32();
                if (usage.TryGetProperty("completion_tokens", out var ct)) completion = ct.GetInt32();
            }

            return new LlmChatResponse(true, content, prompt, completion, (int)sw.ElapsedMilliseconds, null, (int)response.StatusCode);
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogDebug(ex, "LLM completion failed for model {Model}", request.Model);
            return new LlmChatResponse(false, null, null, null, (int)sw.ElapsedMilliseconds, ex.Message, null);
        }
    }

    private static HttpClient CreateClient(int timeoutSeconds)
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false };
        return new HttpClient(handler, disposeHandler: true)
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(10, timeoutSeconds))
        };
    }

    private static string? TryReadError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err))
            {
                if (err.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                    return msg.GetString();
            }
        }
        catch
        {
            // ignore
        }

        return body.Length > 200 ? body[..200] : body;
    }
}
