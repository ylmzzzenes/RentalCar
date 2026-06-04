using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Abstractions.AI.Assistant;
using RentalCar.Application.AI.Models;
using RentalCar.Application.AI.Responses;
using RentalCar.Application.Contracts.AI.Assistant;

namespace RentalCar.Infrastructure.AI.Assistant;

public sealed class AssistantBackedAiService : IAIService
{
    private readonly IAiAssistantService _assistant;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AssistantBackedAiService(IAiAssistantService assistant, IHttpContextAccessor httpContextAccessor)
    {
        _assistant = assistant;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<AiCompletionResult> ReplyAsync(string userMessage, string sessionId, CancellationToken cancellationToken = default)
    {
        var http = _httpContextAccessor.HttpContext;
        var userId = http?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        int? selectedCarId = null;
        if (http?.Items.TryGetValue("AiSelectedCarId", out var item) == true && item is int carFromItems)
            selectedCarId = carFromItems;
        else if (http?.Request.Query.TryGetValue("carId", out var carIdVal) == true && int.TryParse(carIdVal, out var fromQuery))
            selectedCarId = fromQuery;

        var compareIds = http?.Items["CompareCarIds"] is List<int> list ? list : [];
        var response = await _assistant.HandleAsync(new AiAssistantRequest
        {
            Message = userMessage,
            SessionId = sessionId,
            UserId = userId,
            SelectedCarId = selectedCarId,
            CompareCarIds = compareIds
        }, cancellationToken);

        return Map(response);
    }

    private static AiCompletionResult Map(AiAssistantResponse response)
    {
        var cars = response.Cars.Select(c => new ChatCarCard
        {
            CarId = c.Id,
            Title = c.Title,
            City = c.City,
            Price = c.Price ?? 0,
            PriceUnit = "TL",
            ImageUrl = c.ImageUrl,
            FuelType = c.FuelType,
            BodyType = null
        }).ToList();

        ChatFilterSuggestion? filters = null;
        if (response.Suggestions.Count > 0)
            filters = new ChatFilterSuggestion { Query = response.Suggestions[0] };

        return new AiCompletionResult
        {
            Message = response.Message,
            Intent = response.Intent,
            Cars = cars,
            SuggestedFilters = filters,
            PriceAnalysis = response.PriceAnalysis,
            ReliabilityAnalysis = response.ReliabilityAnalysis,
            FollowUpQuestions = response.FollowUpQuestions,
            ListingCompleteness = response.ListingCompleteness,
            SellerQuestions = response.SellerQuestions,
            ImprovedDescription = response.ImprovedDescription,
            ComparisonResult = response.ComparisonResult
        };
    }

}
