using System.Net;
using System.Net.Http.Json;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Ai;
using AirlineReservation.IntegrationTests.Fixtures;
using Xunit;

namespace AirlineReservation.IntegrationTests.Controllers;

public class AiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Chat_BaggageQuestion_Returns200WithSuggestions()
    {
        var request = new AiChatRequestDto
        {
            Message = "Baqaj qaydaları necədir və neçə kq apara bilərəm?",
            Language = "az"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Baggage", result.Data.Category);
        Assert.NotEmpty(result.Data.Answer);
        Assert.NotEmpty(result.Data.SuggestedQuestions);
    }

    [Fact]
    public async Task Chat_EnglishRefundQuestion_Returns200WithRefundDetails()
    {
        var request = new AiChatRequestDto
        {
            Message = "Can I get a refund if I cancel my flight?",
            Language = "en"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/ai/chat", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AiChatResponseDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Refund", result.Data.Category);
        Assert.Equal("my-trips.html", result.Data.ActionUrl);
    }
}
