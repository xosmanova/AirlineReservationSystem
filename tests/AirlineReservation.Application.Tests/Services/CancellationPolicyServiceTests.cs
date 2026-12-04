using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.Application.Tests.Services;

public class CancellationPolicyServiceTests
{
    private readonly CancellationPolicyService _sut = new();
    private static readonly DateTime FixedNowUtc = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(31.0)]   // 31 days
    [InlineData(45.0)]   // 45 days
    [InlineData(60.0)]   // 60 days
    public void CalculateRefund_MoreThan30DaysBeforeDeparture_Returns100PercentRefund(double daysAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddDays(daysAhead);
        decimal totalAmount = 200.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(100m, result.RefundPercentage);
        Assert.Equal(200.00m, result.RefundAmount);
        Assert.Equal(0m, result.PenaltyAmount);
        Assert.Contains("100%", result.Reason);
        Assert.Equal(ApiCodes.RefundTierOver30Days, result.ReasonCode);
    }

    [Theory]
    [InlineData(21.0)]   // 21 days
    [InlineData(25.0)]   // 25 days
    [InlineData(30.0)]   // exactly 30 days
    public void CalculateRefund_Between20And30DaysBeforeDeparture_Returns80PercentRefund(double daysAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddDays(daysAhead);
        decimal totalAmount = 200.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(80m, result.RefundPercentage);
        Assert.Equal(160.00m, result.RefundAmount);
        Assert.Equal(40.00m, result.PenaltyAmount);
        Assert.Contains("80%", result.Reason);
        Assert.Equal(ApiCodes.RefundTier20To30Days, result.ReasonCode);
    }

    [Theory]
    [InlineData(15.0)]   // 15 days
    [InlineData(18.0)]   // 18 days
    [InlineData(20.0)]   // exactly 20 days
    public void CalculateRefund_Between14And20DaysBeforeDeparture_Returns60PercentRefund(double daysAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddDays(daysAhead);
        decimal totalAmount = 200.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(60m, result.RefundPercentage);
        Assert.Equal(120.00m, result.RefundAmount);
        Assert.Equal(80.00m, result.PenaltyAmount);
        Assert.Contains("60%", result.Reason);
        Assert.Equal(ApiCodes.RefundTier14To20Days, result.ReasonCode);
    }

    [Theory]
    [InlineData(8.0)]    // 8 days
    [InlineData(10.0)]   // 10 days
    [InlineData(14.0)]   // exactly 14 days
    public void CalculateRefund_Between7And14DaysBeforeDeparture_Returns50PercentRefund(double daysAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddDays(daysAhead);
        decimal totalAmount = 200.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(50m, result.RefundPercentage);
        Assert.Equal(100.00m, result.RefundAmount);
        Assert.Equal(100.00m, result.PenaltyAmount);
        Assert.Contains("50%", result.Reason);
        Assert.Equal(ApiCodes.RefundTier7To14Days, result.ReasonCode);
    }

    [Theory]
    [InlineData(2.0)]    // 2 days
    [InlineData(4.0)]    // 4 days
    [InlineData(7.0)]    // exactly 7 days
    public void CalculateRefund_Between1And7DaysBeforeDeparture_Returns40PercentRefund(double daysAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddDays(daysAhead);
        decimal totalAmount = 200.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(40m, result.RefundPercentage);
        Assert.Equal(80.00m, result.RefundAmount);
        Assert.Equal(120.00m, result.PenaltyAmount);
        Assert.Contains("40%", result.Reason);
        Assert.Equal(ApiCodes.RefundTier1To7Days, result.ReasonCode);
    }

    [Theory]
    [InlineData(24.0)]   // exactly 24 hours
    [InlineData(12.0)]   // 12 hours
    [InlineData(2.0)]    // 2 hours
    [InlineData(0.01)]   // 36 seconds before departure
    public void CalculateRefund_LessThanOrEqualTo24HoursBeforeDeparture_Returns20PercentRefund(double hoursAhead)
    {
        var departureTimeUtc = FixedNowUtc.AddHours(hoursAhead);
        decimal totalAmount = 300.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(20m, result.RefundPercentage);
        Assert.Equal(60.00m, result.RefundAmount);
        Assert.Equal(240.00m, result.PenaltyAmount);
        Assert.Contains("20%", result.Reason);
        Assert.Equal(ApiCodes.RefundTierWithin24Hours, result.ReasonCode);
    }

    [Fact]
    public void CalculateRefund_ExactDepartureTime_ReturnsDisallowed()
    {
        var departureTimeUtc = FixedNowUtc;
        decimal totalAmount = 250.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.False(result.CanCancel);
        Assert.Equal(0m, result.RefundPercentage);
        Assert.Equal(0m, result.RefundAmount);
        Assert.Equal(250.00m, result.PenaltyAmount);
        Assert.Contains("passed", result.Reason);
        Assert.Equal(ApiCodes.CancellationNotAllowed, result.ReasonCode);
    }

    [Fact]
    public void CalculateRefund_PastDepartureTime_ReturnsDisallowed()
    {
        var departureTimeUtc = FixedNowUtc.AddHours(-2);
        decimal totalAmount = 180.00m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.False(result.CanCancel);
        Assert.Equal(0m, result.RefundPercentage);
        Assert.Equal(0m, result.RefundAmount);
        Assert.Equal(180.00m, result.PenaltyAmount);
    }

    [Fact]
    public void CalculateRefund_OddAmountFiftyPercent_RoundsCentAccuratelyAndSumsToTotal()
    {
        var departureTimeUtc = FixedNowUtc.AddDays(10);
        decimal totalAmount = 125.75m;

        var result = _sut.CalculateRefund(totalAmount, departureTimeUtc, FixedNowUtc);

        Assert.True(result.CanCancel);
        Assert.Equal(62.88m, result.RefundAmount);
        Assert.Equal(62.87m, result.PenaltyAmount);
        Assert.Equal(totalAmount, result.RefundAmount + result.PenaltyAmount);
    }

    [Fact]
    public void CalculateRefund_NegativeAmount_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _sut.CalculateRefund(-100m, FixedNowUtc.AddDays(1), FixedNowUtc));
    }

    [Fact]
    public void ServiceRegistration_RegistersCancellationPolicyServiceAsSingleton()
    {
        var services = new ServiceCollection();
        services.AddApplicationServices();

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ICancellationPolicyService));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        Assert.Equal(typeof(CancellationPolicyService), descriptor.ImplementationType);
    }
}
