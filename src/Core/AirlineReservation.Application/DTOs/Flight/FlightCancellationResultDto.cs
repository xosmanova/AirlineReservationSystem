namespace AirlineReservation.Application.DTOs.Flight;

public sealed record FlightCancellationResultDto(
    int FlightId,
    string FlightNumber,
    int CancelledBookingsCount,
    decimal TotalRefundedAmount,
    DateTime CancelledAtUtc
);
