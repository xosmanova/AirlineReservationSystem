using AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class UpdateFlightStatusCommandValidatorTests
{
    private readonly UpdateFlightStatusCommandValidator _validator = new();

    [Theory]
    [InlineData(FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Delayed)]
    [InlineData(FlightStatus.Cancelled)]
    public void KnownStatus_IsValid(FlightStatus status) =>
        Assert.True(_validator.Validate(new UpdateFlightStatusCommand(1, status)).IsValid);

    [Theory]
    [InlineData(0)] // missing "status" in the body
    [InlineData(99)]
    public void UnknownStatus_IsRejected(int status) =>
        Assert.False(_validator.Validate(new UpdateFlightStatusCommand(1, (FlightStatus)status)).IsValid);

    [Fact]
    public void NonPositiveId_IsRejected() =>
        Assert.False(_validator.Validate(new UpdateFlightStatusCommand(0, FlightStatus.Delayed)).IsValid);
}
