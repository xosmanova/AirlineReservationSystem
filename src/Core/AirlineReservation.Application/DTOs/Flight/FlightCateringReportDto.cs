namespace AirlineReservation.Application.DTOs.Flight;

/// <summary>
/// Aggregated count and extra revenue for a single in-flight meal option.
/// </summary>
public sealed record MealCateringItemDto(string MealOption, int Count, decimal UnitPrice, decimal Revenue);

/// <summary>
/// Aggregated count for a single baggage allowance option on a flight.
/// </summary>
public sealed record BaggageSummaryItemDto(string BaggageOption, int Count);

/// <summary>
/// Flight-level catering manifest and baggage loading summary computed from active tickets.
/// </summary>
public class FlightCateringReportDto
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public int TotalActivePassengers { get; set; }
    public decimal ExtraMealRevenue { get; set; }
    public List<MealCateringItemDto> Meals { get; set; } = [];
    public List<BaggageSummaryItemDto> Baggage { get; set; } = [];
}
