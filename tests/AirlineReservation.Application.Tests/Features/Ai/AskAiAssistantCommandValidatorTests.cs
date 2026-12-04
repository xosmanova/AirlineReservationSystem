using AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Ai;

public class AskAiAssistantCommandValidatorTests
{
    private readonly AskAiAssistantCommandValidator _validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(500, true)]
    [InlineData(501, false)]
    [InlineData(100_000, false)]
    public void Message_LengthIsBetween1And500(int length, bool valid)
    {
        var result = _validator.Validate(new AskAiAssistantCommand(new string('a', length), "az"));

        Assert.Equal(valid, result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Message_EmptyOrWhitespace_IsInvalid(string message)
    {
        Assert.False(_validator.Validate(new AskAiAssistantCommand(message, "az")).IsValid);
    }

    [Theory]
    [InlineData("az", true)]
    [InlineData("en", true)]
    [InlineData("EN", true)]
    [InlineData(null, true)]   // omitted: the service treats it as "az"
    [InlineData("fr", false)]
    [InlineData("", false)]
    [InlineData("azerbaijani", false)]
    public void Language_MustBeAzOrEn(string? language, bool valid)
    {
        Assert.Equal(valid, _validator.Validate(new AskAiAssistantCommand("Salam", language)).IsValid);
    }
}
