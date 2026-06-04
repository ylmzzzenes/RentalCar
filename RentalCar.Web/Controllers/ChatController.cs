using Microsoft.AspNetCore.Mvc;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.AI.Requests;
using RentalCar.Application.AI.Responses;
using RentalCar.Application.Common.ContentSafety;

namespace RentalCar.Controllers
{
    [Route("chat")]
    public class ChatController : Controller
    {
        private readonly IAIService _aiService;

        public ChatController(IAIService aiService)
        {
            _aiService = aiService;
        }

        [HttpPost("message")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Message([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (request is null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { error = "Mesaj boş olamaz." });
            }

            var message = request.Message.Trim();
            if (AbusiveContentFilter.ContainsAbusiveLanguage(message))
                return BadRequest(new { error = AbusiveContentFilter.DefaultErrorMessage });

            var sessionId = ResolveSessionId(request.SessionId);
            if (request.SelectedCarId is > 0)
                HttpContext.Items["AiSelectedCarId"] = request.SelectedCarId.Value;
            if (request.CompareCarIds is { Count: >= 2 })
                HttpContext.Items["CompareCarIds"] = request.CompareCarIds.Take(4).ToList();

            try
            {
                var aiResult = await _aiService.ReplyAsync(message, sessionId, cancellationToken);
                var response = new ChatResponse
                {
                    Message = aiResult.Message,
                    Intent = aiResult.Intent,
                    Cars = aiResult.Cars,
                    SuggestedFilters = aiResult.SuggestedFilters,
                    PriceAnalysis = aiResult.PriceAnalysis,
                    ReliabilityAnalysis = aiResult.ReliabilityAnalysis,
                    FollowUpQuestions = aiResult.FollowUpQuestions,
                    ListingCompleteness = aiResult.ListingCompleteness,
                    SellerQuestions = aiResult.SellerQuestions,
                    ImprovedDescription = aiResult.ImprovedDescription,
                    ComparisonResult = aiResult.ComparisonResult
                };
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch
            {
                return StatusCode(500, new { error = "Asistan şu an yanıt veremiyor. Lütfen tekrar deneyin." });
            }
        }

        private string ResolveSessionId(string? requested)
        {
            const string key = "ai-session-id";
            var fromSession = HttpContext.Session.GetString(key);
            if (!string.IsNullOrWhiteSpace(fromSession)) return fromSession;

            var newId = string.IsNullOrWhiteSpace(requested) ? Guid.NewGuid().ToString("N") : requested;
            HttpContext.Session.SetString(key, newId);
            return newId;
        }
    }
}
