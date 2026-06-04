namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class AiAssistantRequest
{
    public string Message { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public int? SelectedCarId { get; set; }
    public IReadOnlyList<int> CompareCarIds { get; set; } = Array.Empty<int>();
}
