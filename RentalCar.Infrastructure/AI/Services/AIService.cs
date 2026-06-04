using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.Infrastructure.AI;
using RentalCar.Infrastructure.AI.Models;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.AI.Configuration;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.AI.Models;
using RentalCar.Application.AI.Responses;

namespace RentalCar.AI.Services
{
    public class AIService : IAIService
    {
        private const int MaxToolRoundtrip = 2;
        private readonly LlmChatCompletionClient _llmClient;
        private readonly OpenAiOptions _options;
        private readonly IConfiguration _configuration;
        private readonly IIntentClassifier _intentClassifier;
        private readonly IConversationMemoryService _memoryService;
        private readonly IToolLayerService _toolLayerService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AIService> _logger;

        public AIService(
            LlmChatCompletionClient llmClient,
            IConfiguration configuration,
            IIntentClassifier intentClassifier,
            IConversationMemoryService memoryService,
            IToolLayerService toolLayerService,
            IHttpContextAccessor httpContextAccessor,
            IMemoryCache cache,
            ILogger<AIService> logger)
        {
            _llmClient = llmClient;
            _logger = logger;
            _configuration = configuration;
            _options = LoadAssistantOptions(configuration);
            _intentClassifier = intentClassifier;
            _memoryService = memoryService;
            _toolLayerService = toolLayerService;
            _httpContextAccessor = httpContextAccessor;
            _cache = cache;

            if (string.IsNullOrWhiteSpace(ResolveApiKey()))
                _logger.LogWarning("AIService has no LLM API key configured.");
        }

        public async Task<AiCompletionResult> ReplyAsync(string userMessage, string sessionId, CancellationToken cancellationToken = default)
        {
            var intent = _intentClassifier.Classify(userMessage);
            ValidateInput(userMessage);
            EnsureRateLimit();

            await _memoryService.AppendAsync(sessionId, "user", userMessage, cancellationToken);

            var history = await _memoryService.GetMessagesAsync(sessionId, cancellationToken);
            var messageList = BuildMessages(history, userMessage);

            if (string.IsNullOrWhiteSpace(ResolveApiKey()))
            {
                _logger.LogWarning("AI fallback active because API key is missing. PromptVersion: {PromptVersion}", _options.PromptVersion);
                var fallback = await BuildToolOnlyFallbackAsync(intent, userMessage, cancellationToken);
                await _memoryService.AppendAsync(sessionId, "assistant", fallback.Message, cancellationToken);
                fallback.Intent = intent;
                return fallback;
            }

            var toolDefsJson = _toolLayerService.BuildToolDefinitionJson();
            OpenAiResponse firstPass;
            try
            {
                firstPass = await CreateChatCompletionWithRetryAsync(messageList, toolDefsJson, true, cancellationToken);
            }
            catch (InvalidOperationException ex) when (IsUnsupportedToolsError(ex))
            {
                _logger.LogWarning("Model {Model} does not support OpenAI tools; retrying without tool_choice.", _options.Model);
                firstPass = await CreateChatCompletionWithRetryAsync(messageList, toolDefsJson, false, cancellationToken);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("invalid_api_key", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError(ex, "Invalid API key. Falling back to tool-only response.");
                var fallback = await BuildToolOnlyFallbackAsync(intent, userMessage, cancellationToken);
                await _memoryService.AppendAsync(sessionId, "assistant", fallback.Message, cancellationToken);
                fallback.Intent = intent;
                return fallback;
            }

            var collectedCars = new List<ChatCarCard>();
            ChatFilterSuggestion? suggestedFilters = null;
            var answer = firstPass.Content;

            if (firstPass.ToolCalls.Count == 0 &&
                TryExtractToolCallFromText(firstPass.Content, out var embeddedTool, out var embeddedArgs))
            {
                _logger.LogInformation("Embedded tool JSON detected in model text; executing {Tool}.", embeddedTool);
                var exec = await _toolLayerService.ExecuteAsync(embeddedTool, embeddedArgs, cancellationToken);
                if (exec.Cars.Count > 0) collectedCars = exec.Cars;
                if (exec.SuggestedFilters is not null) suggestedFilters = exec.SuggestedFilters;
                answer = exec.Cars.Count > 0
                    ? $"{exec.Cars.Count} uygun araç buldum. Kartlardan inceleyebilirsin."
                    : "Bu kriterlerde araç bulamadım; marka veya modeli farklı yazmayı deneyebilirsin.";
                await _memoryService.AppendAsync(sessionId, "assistant", answer, cancellationToken);
                return new AiCompletionResult
                {
                    Message = answer,
                    Intent = intent,
                    Cars = collectedCars,
                    SuggestedFilters = suggestedFilters
                };
            }

            var current = firstPass;
            var round = 0;
            while (current.ToolCalls.Count > 0 && round < MaxToolRoundtrip)
            {
                round++;
                var assistantWithToolCalls = new JsonObject
                {
                    ["role"] = "assistant",
                    ["content"] = current.Content
                };

                var toolCallsJson = new JsonArray();
                var toolMessages = new List<JsonObject>();
                foreach (var toolCall in current.ToolCalls)
                {
                    var exec = await _toolLayerService.ExecuteAsync(toolCall.Name, toolCall.Arguments.GetRawText(), cancellationToken);
                    if (exec.Cars.Count > 0) collectedCars = exec.Cars;
                    if (exec.SuggestedFilters is not null) suggestedFilters = exec.SuggestedFilters;

                    toolCallsJson.Add(new JsonObject
                    {
                        ["id"] = toolCall.Id,
                        ["type"] = "function",
                        ["function"] = new JsonObject
                        {
                            ["name"] = toolCall.Name,
                            ["arguments"] = toolCall.Arguments.GetRawText()
                        }
                    });

                    toolMessages.Add(new JsonObject
                    {
                        ["role"] = "tool",
                        ["tool_call_id"] = toolCall.Id,
                        ["content"] = exec.ResultJson
                    });
                }

                assistantWithToolCalls["tool_calls"] = toolCallsJson;
                messageList.Add(assistantWithToolCalls);
                foreach (var toolMessage in toolMessages)
                {
                    messageList.Add(toolMessage);
                }

                current = await CreateChatCompletionWithRetryAsync(messageList, toolDefsJson, true, cancellationToken);
                answer = current.Content;
            }

            if (string.IsNullOrWhiteSpace(answer))
            {
                answer = "Talebinizi isledim. Ilanlari filtreleyip uygun secenekleri inceleyebilirsiniz.";
            }

            await _memoryService.AppendAsync(sessionId, "assistant", answer, cancellationToken);

            return new AiCompletionResult
            {
                Message = answer,
                Intent = intent,
                Cars = collectedCars,
                SuggestedFilters = suggestedFilters
            };
        }

        private static void ValidateInput(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                throw new InvalidOperationException("Mesaj bos olamaz.");
            if (message.Length > 1000)
                throw new InvalidOperationException("Mesaj en fazla 1000 karakter olabilir.");
        }

        private void EnsureRateLimit()
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var key = $"ai-rate:{ip}";
            var now = DateTime.UtcNow;
            var window = TimeSpan.FromMinutes(1);
            var maxRequests = 20;

            var timestamps = _cache.GetOrCreate(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                return new List<DateTime>();
            })!;

            lock (timestamps)
            {
                timestamps.RemoveAll(t => now - t > window);
                if (timestamps.Count >= maxRequests)
                    throw new InvalidOperationException("Cok fazla istek gonderildi. Lutfen 1 dakika sonra tekrar deneyin.");
                timestamps.Add(now);
            }
        }

        private JsonArray BuildMessages(List<ConversationMessage> history, string userMessage)
        {
            var messages = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "system",
                    ["content"] =
                        "Sen RentalCar AI Assistant'sin. Bu platform SATILIK ilan arama, fiyat analizi, ilan guvenilirligi ve satin alma karari icin kullanilir. Kiralama desteklenmez. PromptVersion=" + _options.PromptVersion + ". " +
                        "Kisa, net ve guvenli cevap ver. " +
                        "Asla uydurma bilgi verme. Emin degilsen bunu acikca soyle. " +
                        "FIYAT TAHMINI YAPMA: analyze_car_price veya benzeri tool sonuclarindaki sayilari yorumla; yeni fiyat uretme. " +
                        "Arac arama, analyze_car_price, oneri ve SSS icin tool kullan. Kiralama sorularinda modulun kapali oldugunu soyle. " +
                        "Tool sonucu olmadan kesin fiyat, uygunluk veya teknik iddia kurma. " +
                        "Yanitta markdown tablo kullanma. " +
                        "Kullanici sadece genel soru sorarsa once netlestirici ama tek cumlelik soru sor. " +
                        "Tool sonucu varsa oncelikle o sonuca dayan, olmayan alanlari tahmin etme. " +
                        "Arac ararken search_cars aracını kullan ve kullanıcının marka/model/seri soyledigi metni mutlaka `query` alanına yaz; sadece sehir veya kasa tipi ile sinirli kalma."
                }
            };

            foreach (var item in history.TakeLast(10))
            {
                messages.Add(new JsonObject
                {
                    ["role"] = item.Role,
                    ["content"] = item.Content
                });
            }

            messages.Add(new JsonObject
            {
                ["role"] = "user",
                ["content"] = userMessage
            });

            return messages;
        }

        private async Task<OpenAiResponse> CreateChatCompletionWithRetryAsync(
            JsonArray messages,
            string toolsJson,
            bool allowTools,
            CancellationToken cancellationToken)
        {
            var attempts = Math.Max(1, _options.RetryCount + 1);
            Exception? lastError = null;

            for (var attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    return await CreateChatCompletionAsync(messages, toolsJson, allowTools, cancellationToken);
                }
                catch (Exception ex) when (attempt < attempts)
                {
                    lastError = ex;
                    _logger.LogWarning(ex,
                        "AI completion attempt failed. Attempt: {Attempt}/{Attempts}, Model: {Model}, BaseUrl: {BaseUrl}",
                        attempt, attempts, _options.Model, _options.BaseUrl);
                    await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cancellationToken);
                }
            }

            _logger.LogError(lastError, "AI completion failed after retries. Model: {Model}, BaseUrl: {BaseUrl}", _options.Model, _options.BaseUrl);
            throw lastError ?? new InvalidOperationException("AI completion failed.");
        }

        private async Task<OpenAiResponse> CreateChatCompletionAsync(
            JsonArray messages,
            string toolsJson,
            bool allowTools,
            CancellationToken cancellationToken)
        {
            var payload = new JsonObject
            {
                ["model"] = _options.Model,
                ["temperature"] = 0.1,
                ["messages"] = JsonNode.Parse(messages.ToJsonString())
            };

            if (allowTools)
            {
                payload["tools"] = JsonNode.Parse(toolsJson);
                payload["tool_choice"] = "auto";
            }

            var apiKey = ResolveApiKey();
            _logger.LogInformation(
                "Sending AI completion request. Model: {Model}, PromptVersion: {PromptVersion}, AllowTools: {AllowTools}",
                _options.Model, _options.PromptVersion, allowTools);

            var (statusCode, raw) = await _llmClient.PostPayloadAsync(
                _options.BaseUrl,
                apiKey,
                payload.ToJsonString(),
                _options.SiteUrl,
                _options.AppName,
                _options.TimeoutSeconds,
                cancellationToken);

            if (statusCode < 200 || statusCode >= 300)
            {
                if (statusCode == 429)
                    throw new InvalidOperationException(
                        "OpenRouter ucretsiz model gunluk limiti doldu. Biraz bekleyin veya OpenRouter hesabiniza kredi ekleyin.");
                throw new InvalidOperationException($"LLM istegi basarisiz: {statusCode} - {raw}");
            }

            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            var first = root.GetProperty("choices")[0].GetProperty("message");
            var content = first.TryGetProperty("content", out var contentNode) && contentNode.ValueKind == JsonValueKind.String
                ? contentNode.GetString() ?? string.Empty
                : string.Empty;

            var toolCalls = new List<OpenAiToolCall>();
            if (first.TryGetProperty("tool_calls", out var toolNode) && toolNode.ValueKind == JsonValueKind.Array)
            {
                foreach (var tc in toolNode.EnumerateArray())
                {
                    var function = tc.GetProperty("function");
                    var args = function.GetProperty("arguments").GetString() ?? "{}";
                    using var argsDoc = JsonDocument.Parse(args);
                    toolCalls.Add(new OpenAiToolCall
                    {
                        Id = tc.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N"),
                        Name = function.GetProperty("name").GetString() ?? string.Empty,
                        Arguments = argsDoc.RootElement.Clone()
                    });
                }
            }

            return new OpenAiResponse
            {
                Content = content,
                ToolCalls = toolCalls
            };
        }

        private async Task<AiCompletionResult> BuildToolOnlyFallbackAsync(string intent, string userMessage, CancellationToken cancellationToken)
        {
            switch (intent)
            {
                case "fallback":
                    return new AiCompletionResult
                    {
                        Message = "Merhaba! Hangi marka veya modeli arıyorsun? Örnek: \"İstanbul dizel SUV\" veya \"Toyota Corolla\".",
                        Intent = "fallback"
                    };
                case "rental_disabled":
                    return new AiCompletionResult
                    {
                        Message = "Kiralama modulu su an kapali. Satilik ilanlar icin marka/model yazabilir, ilan numarasi ile fiyat analizi isteyebilir veya detay sayfasindan Satın Al akisini kullanabilirsin.",
                        Intent = "rental_disabled"
                    };
                case "car_search":
                {
                    var result = await _toolLayerService.ExecuteAsync(
                        "search_cars",
                        JsonSerializer.Serialize(new
                        {
                            query = userMessage,
                            city = ExtractCity(userMessage),
                            vehicle_type = ExtractVehicleType(userMessage),
                            min_price = ExtractMinPrice(userMessage),
                            max_price = ExtractMaxPrice(userMessage),
                            fuel_type = ExtractFuelType(userMessage)
                        }),
                        cancellationToken);

                    return new AiCompletionResult
                    {
                        Message = result.Cars.Count > 0
                            ? $"{result.Cars.Count} uygun arac buldum. Kartlardan inceleyebilirsin."
                            : "Bu kriterlerde arac bulamadim, filtreyi biraz genisletelim.",
                        Cars = result.Cars,
                        SuggestedFilters = result.SuggestedFilters
                    };
                }
                case "recommendation":
                {
                    var result = await _toolLayerService.ExecuteAsync(
                        "recommend_cars",
                        JsonSerializer.Serialize(new
                        {
                            city = ExtractCity(userMessage),
                            preference = userMessage,
                            fuel_type = ExtractFuelType(userMessage),
                            max_price = ExtractMaxPrice(userMessage)
                        }),
                        cancellationToken);

                    return new AiCompletionResult
                    {
                        Message = "Tercihine gore en uygun araclari siraladim.",
                        Cars = result.Cars
                    };
                }
                case "faq":
                {
                    var result = await _toolLayerService.ExecuteAsync(
                        "faq_search",
                        JsonSerializer.Serialize(new { question = userMessage }),
                        cancellationToken);

                    return new AiCompletionResult
                    {
                        Message = JsonDocument.Parse(result.ResultJson).RootElement.TryGetProperty("answer", out var answerNode)
                            ? answerNode.GetString() ?? "Bu konuda yardimci olayim."
                            : "Bu konuda yardimci olayim."
                    };
                }
                case "purchase_pricing":
                    return new AiCompletionResult
                    {
                        Message = "Ilan fiyat analizi icin ilan numarasini yaz (ornek: \"175 numarali arac pahali mi\"). Detay sayfasinda Fiyat Zekasi ve guven skoru kartlarini da gorebilirsin.",
                        Intent = "purchase_pricing"
                    };
                default:
                {
                    var result = await _toolLayerService.ExecuteAsync(
                        "search_cars",
                        JsonSerializer.Serialize(new
                        {
                            query = userMessage,
                            city = ExtractCity(userMessage),
                            vehicle_type = ExtractVehicleType(userMessage),
                            min_price = ExtractMinPrice(userMessage),
                            max_price = ExtractMaxPrice(userMessage),
                            fuel_type = ExtractFuelType(userMessage)
                        }),
                        cancellationToken);

                    return new AiCompletionResult
                    {
                        Message = result.Cars.Count > 0
                            ? $"{result.Cars.Count} ilan listeliyorum. Daha net sonuc icin marka veya model de yazabilirsin."
                            : "Eslesen ilan yok; marka/model veya butceyi farklilastirmayi dene.",
                        Cars = result.Cars,
                        SuggestedFilters = result.SuggestedFilters
                    };
                }
            }
        }

        private static string? ExtractCity(string message)
        {
            var cities = new[]
            {
                "istanbul", "ankara", "izmir", "bursa", "antalya", "adana", "konya", "gaziantep",
                "kayseri", "mersin", "eskisehir", "diyarbakir", "samsun", "denizli", "sakarya",
                "malatya", "kahramanmaras", "erzurum", "van", "batman", "elazig", "tekirdag"
            };
            var text = message.ToLowerInvariant().Replace('ı', 'i');
            return cities.FirstOrDefault(text.Contains);
        }

        private static string? ExtractVehicleType(string message)
        {
            var text = message.ToLowerInvariant();
            if (text.Contains("suv")) return "SUV";
            if (text.Contains("sedan")) return "Sedan";
            if (text.Contains("hatch")) return "Hatchback";
            if (text.Contains("minivan")) return "Minivan";
            return null;
        }

        private static string? ExtractFuelType(string message)
        {
            var text = message.ToLowerInvariant();
            if (text.Contains("dizel")) return "Dizel";
            if (text.Contains("hibrit")) return "Hibrit";
            if (text.Contains("elektrik")) return "Elektrik";
            if (text.Contains("lpg")) return "Benzin";
            if (text.Contains("benzin")) return "Benzin";
            return null;
        }

        private static decimal? ExtractMaxPrice(string message)
        {
            if (!HasMoneyContext(message)) return null;
            var lower = message.ToLowerInvariant();
            var wantsMax = Regex.IsMatch(lower, @"en\s*fazla|maks|max\b|altında|altinda|bütçe|butce|üst|ust|kadar|geçmez|gecmez");
            var wantsMin = Regex.IsMatch(lower, @"en\s*az|minimum|min\b");
            var amount = ExtractLargestMoneyAmount(message);
            if (!amount.HasValue) return null;
            if (wantsMin && !wantsMax) return null;
            if (wantsMax) return amount;
            if (!wantsMin) return amount;
            return null;
        }

        private static decimal? ExtractMinPrice(string message)
        {
            if (!HasMoneyContext(message)) return null;
            var lower = message.ToLowerInvariant();
            if (!Regex.IsMatch(lower, @"en\s*az|minimum|min\b")) return null;
            return ExtractLargestMoneyAmount(message);
        }

        private static bool HasMoneyContext(string message)
        {
            var lower = message.ToLowerInvariant();
            return lower.Contains("tl") || lower.Contains("lira") || lower.Contains("bin") || lower.Contains("milyon")
                || lower.Contains("bütçe") || lower.Contains("butce");
        }

        private static decimal? ExtractLargestMoneyAmount(string message)
        {
            decimal? best = null;
            foreach (Match m in Regex.Matches(message, @"(?<num>\d{1,3}(?:[.\s]\d{3})+|\d+)\s*(?<mul>bin|milyon|mi)?", RegexOptions.IgnoreCase))
            {
                var raw = m.Groups["num"].Value.Replace(".", "").Replace(" ", "");
                if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var n))
                    continue;
                var mul = m.Groups["mul"].Value.ToLowerInvariant();
                if (mul is "bin") n *= 1000;
                if (mul.Contains("milyon") || mul == "mi") n *= 1_000_000;
                if (!best.HasValue || n > best.Value) best = n;
            }

            return best;
        }

        private static OpenAiOptions LoadAssistantOptions(IConfiguration configuration)
        {
            var options = new OpenAiOptions();
            configuration.GetSection("Assistant").Bind(options);

            if (string.IsNullOrWhiteSpace(options.Model))
                options.Model = "llama-3.3-70b-versatile";
            if (string.IsNullOrWhiteSpace(options.BaseUrl))
                options.BaseUrl = "https://api.groq.com/openai/v1";

            options.ApiKey = FirstNonEmpty(
                options.ApiKey,
                configuration["Assistant:ApiKey"],
                configuration["OpenAI:ApiKey"],
                Environment.GetEnvironmentVariable("GROQ_API_KEY"),
                Environment.GetEnvironmentVariable("OPENAI_API_KEY"));

            if (string.IsNullOrWhiteSpace(options.SiteUrl))
                options.SiteUrl = configuration["OpenRouter:SiteUrl"] ?? "http://localhost:5221";
            if (string.IsNullOrWhiteSpace(options.AppName))
                options.AppName = configuration["OpenRouter:AppName"] ?? "CarSales";

            return options;
        }

        private string ResolveApiKey() => _options.ApiKey;

        private static bool TryExtractToolCallFromText(string content, out string toolName, out string argumentsJson)
        {
            toolName = string.Empty;
            argumentsJson = "{}";
            if (string.IsNullOrWhiteSpace(content))
                return false;

            var text = content.Trim();

            if (text.StartsWith('['))
            {
                try
                {
                    using var outer = JsonDocument.Parse(text);
                    foreach (var element in outer.RootElement.EnumerateArray())
                    {
                        if (element.TryGetProperty("text", out var textNode) && textNode.ValueKind == JsonValueKind.String)
                        {
                            text = textNode.GetString() ?? text;
                            break;
                        }
                    }
                }
                catch
                {
                    // keep original text
                }
            }

            text = text.Trim();
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start < 0 || end <= start)
                return false;

            try
            {
                using var doc = JsonDocument.Parse(text[start..(end + 1)]);
                var root = doc.RootElement;

                if (root.TryGetProperty("tool", out var toolNode) && toolNode.ValueKind == JsonValueKind.String)
                {
                    toolName = toolNode.GetString() ?? string.Empty;
                    if (root.TryGetProperty("arguments", out var argsNode))
                        argumentsJson = argsNode.ValueKind == JsonValueKind.String
                            ? argsNode.GetString() ?? "{}"
                            : argsNode.GetRawText();
                    return !string.IsNullOrWhiteSpace(toolName);
                }

                if (root.TryGetProperty("name", out var nameNode) && nameNode.ValueKind == JsonValueKind.String)
                {
                    toolName = nameNode.GetString() ?? string.Empty;
                    if (root.TryGetProperty("arguments", out var argsNode))
                        argumentsJson = argsNode.ValueKind == JsonValueKind.String
                            ? argsNode.GetString() ?? "{}"
                            : argsNode.GetRawText();
                    return !string.IsNullOrWhiteSpace(toolName);
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private static string FirstNonEmpty(params string?[] values)
        {
            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }

            return string.Empty;
        }

        private static bool IsUnsupportedToolsError(InvalidOperationException ex) =>
            ex.Message.Contains("tool_choice", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("tools", StringComparison.OrdinalIgnoreCase)
                && ex.Message.Contains("support", StringComparison.OrdinalIgnoreCase);

        private class OpenAiResponse
        {
            public string Content { get; set; } = string.Empty;
            public List<OpenAiToolCall> ToolCalls { get; set; } = new();
        }
    }
}
