using AirlineReservation.API.Extensions;
using Microsoft.AspNetCore.RateLimiting;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Ai;
using AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// SkyAssistant AI Concierge endpoints for intelligent FAQ, policy consultation, and contextual navigation assistance.
/// </summary>
[Route("api/v1/ai")]
public class AiController : BaseApiController
{
    /// <summary>
    /// Processes a natural language passenger question and returns a structured AI assistant response.
    /// </summary>
    /// <param name="request">Chat question request containing user query and optional language preference.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Standardized ApiResponse containing SkyAssistant response, suggested questions, and actionable deep-links.</returns>
    [HttpPost("chat")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.AiChatPolicy)]
    [ProducesResponseType(typeof(ApiResponse<AiChatResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Chat([FromBody] AiChatRequestDto request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new AskAiAssistantCommand(request.Message, request.Language), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
