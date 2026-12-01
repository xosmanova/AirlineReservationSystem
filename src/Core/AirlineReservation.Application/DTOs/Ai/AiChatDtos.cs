namespace AirlineReservation.Application.DTOs.Ai;

/// <summary>
/// User chat message sent to SkyAssistant AI.
/// </summary>
public class AiChatRequestDto
{
    public string Message { get; set; } = string.Empty;
    public string? Language { get; set; } = "az"; // "az" or "en"
}

/// <summary>
/// AI assistant response with rich suggestions and actionable links.
/// </summary>
public class AiChatResponseDto
{
    public string Answer { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // "Baggage", "Refund", "Tracking", "CheckIn", "Hold", "General"
    public string? ActionUrl { get; set; }
    public string? ActionTitle { get; set; }
    public List<string> SuggestedQuestions { get; set; } = [];
}
