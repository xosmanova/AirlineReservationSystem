using AirlineReservation.Application.DTOs.Ai;

namespace AirlineReservation.Application.Common.Interfaces;

/// <summary>
/// Domain service for SkyAssistant natural language customer support and knowledge retrieval.
/// </summary>
public interface IAiAssistantService
{
    Task<AiChatResponseDto> ProcessQueryAsync(string userMessage, string? language = "az", CancellationToken cancellationToken = default);
}
