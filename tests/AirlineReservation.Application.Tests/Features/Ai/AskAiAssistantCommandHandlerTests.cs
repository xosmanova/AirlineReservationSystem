using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.DTOs.Ai;
using AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Ai;

public class AskAiAssistantCommandHandlerTests
{
    private class FakeAiAssistantService : IAiAssistantService
    {
        public Task<AiChatResponseDto> ProcessQueryAsync(string userMessage, string? language = "az", CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Test",
                Answer = $"Echo: {userMessage} [{language}]",
                SuggestedQuestions = ["Q1", "Q2"]
            });
        }
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsSuccessfulApiResponse()
    {
        var fakeService = new FakeAiAssistantService();
        var handler = new AskAiAssistantCommandHandler(fakeService);
        var command = new AskAiAssistantCommand("Test message", "az");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Equal("Echo: Test message [az]", result.Data.Answer);
        Assert.Equal("Test", result.Data.Category);
    }
}
