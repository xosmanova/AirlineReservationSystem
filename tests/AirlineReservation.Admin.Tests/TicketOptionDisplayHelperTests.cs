using AirlineReservation.Admin.Helpers;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class TicketOptionDisplayHelperTests
{
    [Theory]
    [InlineData("Standard", "Standart qəlyanaltı")]
    [InlineData("Breakfast", "İsti səhər yeməyi")]
    [InlineData("Vegetarian", "Vegetarian menyusu")]
    [InlineData("Halal", "Halal xüsusi menyu")]
    [InlineData("CustomKosher", "CustomKosher")]
    public void GetMealDisplayName_MapsKnownCodesAndFallsBackToRawCode(string code, string expected)
    {
        Assert.Equal(expected, TicketOptionDisplayHelper.GetMealDisplayName(code));
    }

    [Theory]
    [InlineData("Standard", "Standart (20 kq)")]
    [InlineData("Heavy20", "Əlavə +20 kq")]
    [InlineData("Heavy32", "Əlavə +32 kq")]
    [InlineData("Heavy50", "Heavy50")]
    public void GetBaggageDisplayName_MapsKnownCodesAndFallsBackToRawCode(string code, string expected)
    {
        Assert.Equal(expected, TicketOptionDisplayHelper.GetBaggageDisplayName(code));
    }
}
