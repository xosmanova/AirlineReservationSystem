namespace AirlineReservation.Application.DTOs.Flight;

/// <param name="FlightId">The cancelled flight.</param>
/// <param name="FlightNumber">The cancelled flight's number.</param>
/// <param name="CancelledBookingsCount">Active bookings cancelled together with the flight.</param>
/// <param name="TotalRefundedAmount">Amount actually refunded; failed reversals are not included.</param>
/// <param name="CancelledAtUtc">When the flight was cancelled (UTC).</param>
/// <param name="RefundFailedCount">Cancelled bookings whose payment reversal failed (payment status RefundFailed).</param>
public sealed record FlightCancellationResultDto(
    int FlightId,
    string FlightNumber,
    int CancelledBookingsCount,
    decimal TotalRefundedAmount,
    DateTime CancelledAtUtc,
    int RefundFailedCount = 0
);
