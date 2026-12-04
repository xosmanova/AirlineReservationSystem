using AirlineReservation.Application.Common.Helpers;
using Xunit;

namespace AirlineReservation.Application.Tests.Helpers;

public class ContactMaskHelperTests
{
    [Theory]
    [InlineData("test@example.com", "t***@example.com")]
    [InlineData("  ali.aliyev@mail.az ", "a***@mail.az")]
    [InlineData("x@example.com", "x***@example.com")]
    [InlineData("no-at-sign", "***")]
    [InlineData("@example.com", "***")]
    [InlineData("name@", "***")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void MaskEmail_KeepsFirstCharAndDomainOnly(string? input, string expected)
    {
        Assert.Equal(expected, ContactMaskHelper.MaskEmail(input));
    }

    [Theory]
    [InlineData("+994501234567", "+994*****4567")]
    [InlineData("+994 (50) 123-45-67", "+994*****4567")]
    [InlineData("+12025550123", "+120*****0123")]
    [InlineData("0501234567", "*****4567")]   // local number: no country code to keep
    [InlineData("123456", "*****")]           // too short: the last 4 would be most of it
    [InlineData("+12345678", "*****5678")]    // too short for country code + last 4
    [InlineData("abc", "*****")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void MaskPhone_KeepsCountryCodeAndLastFourOnly(string? input, string expected)
    {
        Assert.Equal(expected, ContactMaskHelper.MaskPhone(input));
    }
}
