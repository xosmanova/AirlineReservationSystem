namespace AirlineReservation.Application.Contracts.Persistence;

/// <summary>
/// Grouped database count for a single ticket ancillary option (meal or baggage).
/// </summary>
public sealed record FlightOptionCount(string Option, int Count);

/// <summary>
/// Lean database aggregation projection for flight catering and baggage manifests.
/// </summary>
public sealed record FlightCateringSummaryData(
    int FlightId,
    string FlightNumber,
    IReadOnlyList<FlightOptionCount> MealCounts,
    IReadOnlyList<FlightOptionCount> BaggageCounts);
