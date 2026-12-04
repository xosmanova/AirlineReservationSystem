using AirlineReservation.Application.Common.Constants;
using Xunit;

namespace AirlineReservation.Application.Tests.Common;

public class AncillaryPricingNormalizeTests
{
    [Theory]
    [InlineData(null, "Standard")]
    [InlineData("", "Standard")]
    [InlineData("   ", "Standard")]
    [InlineData("standard", "Standard")]
    [InlineData("heavy20", "Heavy20")]
    [InlineData(" HEAVY32 ", "Heavy32")]
    [InlineData("Lobster", null)]
    [InlineData("Heavy20kg", null)]
    public void NormalizeBaggageOption(string? input, string? expected) =>
        Assert.Equal(expected, AncillaryPricing.NormalizeBaggageOption(input));

    [Theory]
    [InlineData(null, "Standard")]
    [InlineData("breakfast", "Breakfast")]
    [InlineData("VEGETARIAN", "Vegetarian")]
    [InlineData(" halal ", "Halal")]
    [InlineData("Lobster", null)]
    [InlineData("Heavy20", null)] // a baggage option is not a meal
    public void NormalizeMealOption(string? input, string? expected) =>
        Assert.Equal(expected, AncillaryPricing.NormalizeMealOption(input));

    [Fact]
    public void EveryCanonicalOption_NormalizesToItself()
    {
        foreach (var option in AncillaryPricing.OrderedBaggageOptions)
        {
            Assert.Equal(option, AncillaryPricing.NormalizeBaggageOption(option));
        }

        foreach (var option in AncillaryPricing.OrderedMealOptions)
        {
            Assert.Equal(option, AncillaryPricing.NormalizeMealOption(option));
        }
    }
}
