using AirlineReservation.Application.Common.Helpers;
using Xunit;

namespace AirlineReservation.Application.Tests.Common;

public class LogSanitizerTests
{
    [Theory]
    [InlineData("Email test.user@example.com is taken.", "Email t***@example.com is taken.")]
    [InlineData("Call +994501234567 now", "Call +994*****4567 now")]
    [InlineData("Phone +994 50 123 45 67.", "Phone +994*****4567.")]
    [InlineData("Phone 050-123-45-67", "Phone *****4567")]
    public void Mask_HidesEmailsAndPhones(string input, string expected) =>
        Assert.Equal(expected, LogSanitizer.Mask(input));

    [Theory]
    [InlineData("C12345678")]
    [InlineData("AA1234567")]
    [InlineData("AZE12345678")]
    public void Mask_HidesPassportLikeCodes(string passport)
    {
        var masked = LogSanitizer.Mask($"Passport {passport} is in use.");

        Assert.DoesNotContain(passport, masked);
        Assert.StartsWith("Passport ", masked);
        Assert.EndsWith(" is in use.", masked);
    }

    [Theory]
    [InlineData("Booking 42 for flight J2-101 (PNR ABC123) was not found.")]
    [InlineData("Seat 12A is already taken.")]
    [InlineData("Departure 10.11.2026 08:00, 3 seats, total 150.00 AZN.")]
    [InlineData("Passenger details cannot be null.")]
    public void Mask_LeavesOrdinaryMessagesUnchanged(string message) =>
        Assert.Equal(message, LogSanitizer.Mask(message));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Mask_EmptyInput_ReturnsEmpty(string? input) =>
        Assert.Equal(string.Empty, LogSanitizer.Mask(input));
}
