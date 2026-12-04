using AirlineReservation.Admin.Helpers;
using Xunit;

namespace AirlineReservation.Admin.Tests;

public class LogMaskTests
{
    [Theory]
    [InlineData("admin@airline.az", "a***@airline.az")]
    [InlineData("  user@x.com ", "u***@x.com")]
    [InlineData("no-at-sign", "***")]
    [InlineData("@airline.az", "***")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Email_KeepsOnlyTheFirstLetterAndDomain(string? email, string expected) =>
        Assert.Equal(expected, LogMask.Email(email));
}
