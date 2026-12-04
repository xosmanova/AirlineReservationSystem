using AirlineReservation.Application.Common.Helpers;
using Xunit;

namespace AirlineReservation.Application.Tests.Helpers;

public class PassportNumberHelperMaskTests
{
    [Theory]
    [InlineData("C12345678", "****5678")]
    [InlineData("a1234567", "****4567")]          // normalized to upper case first
    [InlineData(" AB-12 34 567 ", "****4567")]  // spaces and hyphens removed before masking
    [InlineData("12345", "****2345")]
    [InlineData("1234", "****")]                // the "last 4" would be the whole number
    [InlineData("AB", "****")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Mask_ShowsOnlyLastFour_WithFixedPrefix(string? input, string expected)
    {
        Assert.Equal(expected, PassportNumberHelper.Mask(input));
    }
}
