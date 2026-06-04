using System.Text.Json;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.AI.Models;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;

namespace RentalCar.AI.Services
{
    public class ToolLayerService : IToolLayerService
    {
        private readonly IRentalService _listingSearchService;
        private readonly IRecommendationService _recommendationService;
        private readonly IFaqService _faqService;
        private readonly ICarInteractionService _carInteractionService;
        private readonly ICarPriceAnalysisService _priceAnalysisService;

        public ToolLayerService(
            IRentalService listingSearchService,
            IRecommendationService recommendationService,
            IFaqService faqService,
            ICarInteractionService carInteractionService,
            ICarPriceAnalysisService priceAnalysisService)
        {
            _listingSearchService = listingSearchService;
            _recommendationService = recommendationService;
            _faqService = faqService;
            _carInteractionService = carInteractionService;
            _priceAnalysisService = priceAnalysisService;
        }

        public string BuildToolDefinitionJson()
        {
            var tools = new object[]
            {
                BuildTool("search_cars", "Sehir, fiyat, arac tipi, yakit ve MARKA/MODEL (query) ile satilik ilan arar. Kullanici marka veya model soylediyse mutlaka query alanina yaz.", new
                {
                    type = "object",
                    properties = new
                    {
                        query = new { type = "string", description = "Marka, model, seri veya kullanici cumlesinden anahtar kelimeler (or. Toyota Corolla, BMW 320)" },
                        city = new { type = "string" },
                        min_price = new { type = "number" },
                        max_price = new { type = "number" },
                        vehicle_type = new { type = "string" },
                        fuel_type = new { type = "string" }
                    }
                }),
                BuildTool("get_car_detail", "Ilan detayini getirir (ilan fiyati, tahmin, teknik ozet).", new
                {
                    type = "object",
                    properties = new
                    {
                        car_id = new { type = "integer" }
                    },
                    required = new[] { "car_id" }
                }),
                BuildTool("recommend_cars", "Kullanici tercihine gore satilik arac onerir.", new
                {
                    type = "object",
                    properties = new
                    {
                        city = new { type = "string" },
                        preference = new { type = "string" },
                        fuel_type = new { type = "string" },
                        max_price = new { type = "number" }
                    }
                }),
                BuildTool("faq_search", "Sik sorulan sorularda cevap arar (satin alma, ilan, guven).", new
                {
                    type = "object",
                    properties = new
                    {
                        question = new { type = "string" }
                    },
                    required = new[] { "question" }
                }),
                BuildTool("analyze_car_price", "Bir ilanin fiyatinin piyasaya gore durumunu analiz eder (pahali mi, ucuz mu, onerilen fiyat).", new
                {
                    type = "object",
                    properties = new
                    {
                        car_id = new { type = "integer", description = "Analiz edilecek arac ilan ID" }
                    },
                    required = new[] { "car_id" }
                })
            };

            return JsonSerializer.Serialize(tools);
        }

        public async Task<ToolExecutionResult> ExecuteAsync(string toolName, string argumentsJson, CancellationToken cancellationToken = default)
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
            var root = doc.RootElement;

            switch (toolName)
            {
                case "search_cars":
                {
                    var searchQuery = GetString(root, "query") ?? GetString(root, "search_query");
                    var city = GetString(root, "city");
                    var vehicleType = GetString(root, "vehicle_type");
                    var fuelType = GetString(root, "fuel_type");
                    var minPrice = GetDecimal(root, "min_price");
                    var maxPrice = GetDecimal(root, "max_price");

                    var cars = await _listingSearchService.SearchCarsAsync(searchQuery, city, vehicleType, minPrice, maxPrice, fuelType, cancellationToken);
                    var payload = new { count = cars.Count, cars };

                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        Cars = cars,
                        SuggestedFilters = new ChatFilterSuggestion
                        {
                            Query = searchQuery,
                            City = city,
                            VehicleType = vehicleType,
                            MinPrice = minPrice,
                            MaxPrice = maxPrice,
                            FuelType = fuelType
                        },
                        ResultJson = JsonSerializer.Serialize(payload)
                    };
                }
                case "get_car_detail":
                {
                    var carId = GetInt(root, "car_id");
                    var detail = await _listingSearchService.GetCarDetailAsync(carId, cancellationToken);
                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        ResultJson = JsonSerializer.Serialize(detail)
                    };
                }
                case "recommend_cars":
                {
                    var city = GetString(root, "city");
                    var preference = GetString(root, "preference");
                    var fuelType = GetString(root, "fuel_type");
                    var maxPrice = GetDecimal(root, "max_price");
                    var cars = await _recommendationService.RecommendCarsAsync(city, preference, fuelType, maxPrice, cancellationToken);
                    var payload = new { count = cars.Count, cars };

                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        Cars = cars,
                        ResultJson = JsonSerializer.Serialize(payload)
                    };
                }
                case "calculate_rental_price":
                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        ResultJson = JsonSerializer.Serialize(new
                        {
                            supported = false,
                            message = "Kiralama modulu devre disi. Ilan fiyati icin analyze_car_price veya ilan detay sayfasini kullanin."
                        })
                    };
                case "faq_search":
                {
                    var question = GetString(root, "question") ?? string.Empty;
                    var faq = _faqService.Search(question);
                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        ResultJson = JsonSerializer.Serialize(faq)
                    };
                }
                case "analyze_car_price":
                {
                    var carId = GetInt(root, "car_id");
                    if (carId <= 0)
                    {
                        return new ToolExecutionResult
                        {
                            ToolName = toolName,
                            ResultJson = JsonSerializer.Serialize(new { error = "Gecerli bir car_id gerekli." })
                        };
                    }

                    var detail = await _carInteractionService.GetCarDetailAsync(carId, null, true, cancellationToken);
                    if (detail?.Car == null)
                    {
                        return new ToolExecutionResult
                        {
                            ToolName = toolName,
                            ResultJson = JsonSerializer.Serialize(new { error = "Arac bulunamadi.", car_id = carId })
                        };
                    }

                    var analysis = await _priceAnalysisService.AnalyzeAsync(
                        detail.Car,
                        detail.SimilarCars,
                        reliabilityScore: null,
                        includeNarrative: true,
                        cancellationToken);

                    var payload = new
                    {
                        car_id = carId,
                        summary = analysis.Summary,
                        position = analysis.PriceLabel,
                        listed_price = analysis.ListedPrice,
                        reference_price = analysis.ReferencePrice,
                        reference_source = analysis.ReferenceSource,
                        predicted_price = analysis.PredictedPrice,
                        market_median = analysis.MarketMedianPrice,
                        negotiation_min = analysis.NegotiationMinPrice,
                        negotiation_max = analysis.NegotiationMaxPrice,
                        difference_percent = analysis.DifferencePercent,
                        confidence = analysis.ConfidenceLevel.ToString(),
                        comparable_count = analysis.SimilarListingCount,
                        positive_factors = analysis.PositiveFactors,
                        risk_factors = analysis.RiskFactors
                    };

                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        ResultJson = JsonSerializer.Serialize(payload)
                    };
                }
                default:
                    return new ToolExecutionResult
                    {
                        ToolName = toolName,
                        ResultJson = JsonSerializer.Serialize(new { error = "Unknown tool." })
                    };
            }
        }

        private static object BuildTool(string name, string description, object parameters)
            => new
            {
                type = "function",
                function = new
                {
                    name,
                    description,
                    parameters
                }
            };

        private static string? GetString(JsonElement root, string name)
            => root.TryGetProperty(name, out var node) && node.ValueKind == JsonValueKind.String ? node.GetString() : null;

        private static int GetInt(JsonElement root, string name)
            => root.TryGetProperty(name, out var node) && node.TryGetInt32(out var result) ? result : 0;

        private static decimal? GetDecimal(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out var node)) return null;
            if (node.ValueKind == JsonValueKind.Number && node.TryGetDecimal(out var d)) return d;
            if (node.ValueKind == JsonValueKind.String && decimal.TryParse(node.GetString(), out var p)) return p;
            return null;
        }
    }
}
