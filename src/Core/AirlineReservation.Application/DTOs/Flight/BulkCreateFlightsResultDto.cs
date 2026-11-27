namespace AirlineReservation.Application.DTOs.Flight;

public sealed record BulkCreateFlightsResultDto(
    int TotalRequestedDates,
    int CreatedFlightsCount,
    int SkippedConflictsCount,
    IReadOnlyList<string> SkippedReasons,
    IReadOnlyList<FlightDto> CreatedFlights
);
