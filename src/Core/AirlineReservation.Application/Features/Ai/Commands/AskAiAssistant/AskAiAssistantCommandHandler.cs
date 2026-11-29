using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Ai;
using MediatR;

namespace AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;

/// <summary>
/// Handles SkyAssistant AI inquiries using the domain AI concierge service.
/// </summary>
public class AskAiAssistantCommandHandler : IRequestHandler<AskAiAssistantCommand, ApiResponse<AiChatResponseDto>>
{
    private readonly IAiAssistantService _aiService;

    public AskAiAssistantCommandHandler(IAiAssistantService aiService)
    {
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
    }

    public async Task<ApiResponse<AiChatResponseDto>> Handle(AskAiAssistantCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = await _aiService.ProcessQueryAsync(request.Message, request.Language, cancellationToken);
        return ApiResponse<AiChatResponseDto>.SuccessResult(response, "SkyAssistant cavabı uğurla hazırlandı.");
    }
}
