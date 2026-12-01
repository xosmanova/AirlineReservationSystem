using AirlineReservation.Application.Common.Services;
using Xunit;

namespace AirlineReservation.Application.Tests.Services;

public class AiAssistantServiceTests
{
    private readonly AiAssistantService _sut = new();

    [Theory]
    [InlineData("baqaj çəkisi nə qədərdir?", "az", "Baggage")]
    [InlineData("Can I bring a luggage on board?", "en", "Baggage")]
    [InlineData("əl yükü neçə kq ola bilər?", "az", "Baggage")]
    public async Task ProcessQueryAsync_BaggageInquiry_ReturnsBaggageCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.NotEmpty(response.Answer);
        Assert.NotNull(response.ActionUrl);
        Assert.NotEmpty(response.SuggestedQuestions);
    }

    [Theory]
    [InlineData("bileti ləğv etmək istəyirəm, qaytarılma necədir?", "az", "Refund")]
    [InlineData("What is the refund penalty percentage?", "en", "Refund")]
    [InlineData("cərimə faizi nə qədərdir?", "az", "Refund")]
    public async Task ProcessQueryAsync_RefundInquiry_ReturnsRefundCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Contains(lang == "en" ? "refund" : "qaytarılma", response.Answer, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("my-trips.html", response.ActionUrl);
    }

    [Theory]
    [InlineData("təyyarəni canlı izləmək olar?", "az", "Tracking")]
    [InlineData("Where is the live flight radar map?", "en", "Tracking")]
    [InlineData("uçuş hazırda hardadır?", "az", "Tracking")]
    public async Task ProcessQueryAsync_TrackingInquiry_ReturnsTrackingCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Equal("tracking.html", response.ActionUrl);
    }

    [Theory]
    [InlineData("10 dəqiqəlik hold nədir?", "az", "Hold")]
    [InlineData("Explain the seat lock and hold guarantee", "en", "Hold")]
    public async Task ProcessQueryAsync_HoldInquiry_ReturnsHoldCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Contains("10", response.Answer);
    }

    [Theory]
    [InlineData("salam necəsən?", "az")]
    [InlineData("hello, how can you help me?", "en")]
    [InlineData("random query that does not match keywords", "en")]
    public async Task ProcessQueryAsync_FallbackOrGreeting_ReturnsGeneralCategory(string message, string lang)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal("General", response.Category);
        Assert.NotEmpty(response.Answer);
        Assert.NotEmpty(response.SuggestedQuestions);
    }
}
