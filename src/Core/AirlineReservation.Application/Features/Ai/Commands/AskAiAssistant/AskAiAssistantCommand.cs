using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Ai;
using MediatR;

namespace AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;

/// <summary>
/// Command to process natural language user questions through SkyAssistant AI.
/// </summary>
public record AskAiAssistantCommand(string Message, string? Language = "az") : IRequest<ApiResponse<AiChatResponseDto>>;
