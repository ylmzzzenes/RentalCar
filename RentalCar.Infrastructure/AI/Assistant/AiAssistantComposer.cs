using Microsoft.Extensions.Configuration;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.Infrastructure.AI.Assistant;

public sealed class AiAssistantComposer
{
    private readonly LlmChatCompletionClient _llm;
    private readonly IConfiguration _configuration;

    public AiAssistantComposer(LlmChatCompletionClient llm, IConfiguration configuration)
    {
        _llm = llm;
        _configuration = configuration;
    }

    public async Task<string> ComposeAsync(string userMessage, string factsJson, CancellationToken ct)
    {
        var llmOpts = AssistantLlmOptionsResolver.Resolve(_configuration);
        if (string.IsNullOrWhiteSpace(llmOpts.ApiKey))
            return BuildFallbackFromFacts(factsJson);

        var timeout = Math.Min(llmOpts.TimeoutSeconds, 25);

        var system = """
            Sen CarSales platformunun Türkçe satış asistanısın.
            Kurallar:
            - SADECE sana verilen JSON verilerindeki araç, fiyat ve skorları kullan; yeni araç veya fiyat uydurma.
            - Başka ilanlarla kıyaslama yapma; kullanıcıya sadece verilen sonuçları özetle.
            - Kısa, net, samimi Türkçe yaz (en fazla 4 cümle).
            - Ham JSON veya tool çağrısı gösterme.
            """;

        var request = new LlmChatRequest(
            llmOpts.BaseUrl,
            llmOpts.ApiKey,
            llmOpts.Model,
            new[]
            {
                ("system", system),
                ("user", $"Kullanıcı: {userMessage}\n\nVeri:\n{factsJson}")
            },
            Temperature: 0.2,
            SiteUrl: llmOpts.SiteUrl,
            AppName: llmOpts.AppName);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(Math.Min(timeout, 25)));

        try
        {
            var response = await _llm.CompleteAsync(request, timeout, cts.Token);
            if (response.Success && !string.IsNullOrWhiteSpace(response.Content))
                return response.Content.Trim();
        }
        catch
        {
            // fall through
        }

        return BuildFallbackFromFacts(factsJson);
    }

    private static string BuildFallbackFromFacts(string factsJson)
    {
        if (factsJson.Contains("price_summary", StringComparison.Ordinal))
            return "Fiyat analizi tamamlandı; karttaki listedeki fiyat ile tahmini değeri karşılaştırabilirsiniz.";
        if (factsJson.Contains("reliability_summary", StringComparison.Ordinal))
            return "Güvenilirlik analizi tamamlandı; skor ve risk faktörlerini karttan inceleyebilirsiniz.";
        if (factsJson.Contains("\"cars\"", StringComparison.Ordinal))
            return "İstediğiniz kriterlere uygun ilanları listeledim; detay için kartlara tıklayabilirsiniz.";
        return "Size nasıl yardımcı olabilirim? İlan arayabilir, fiyat veya güvenilirlik analizi isteyebilirsiniz.";
    }
}
