using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Flights;

namespace AirlineReservation.Admin.Models.Seats;

public enum SeatStatus
{
    Available = 0,
    Occupied = 1,
    Held = 2,
    Blocked = 3
}

public class FlightSeatInventoryViewModel
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string AircraftModel { get; set; } = string.Empty;
    public string OriginAirport { get; set; } = string.Empty;
    public string DestinationAirport { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public FlightStatus Status { get; set; }
    public decimal BasePrice { get; set; }

    public int TotalSeats { get; set; }
    public int AvailableSeatsCount { get; set; }
    public int OccupiedSeatsCount { get; set; }
    public int HeldSeatsCount { get; set; }
    public int BlockedSeatsCount { get; set; }

    public List<SeatInventoryRowViewModel> Rows { get; set; } = [];

    public FlightCateringReportViewModel? CateringReport { get; set; }
    public bool CateringLoadFailed { get; set; }
}

public class FlightCateringReportViewModel
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public int TotalActivePassengers { get; set; }
    public decimal ExtraMealRevenue { get; set; }
    public List<MealCateringItemViewModel> Meals { get; set; } = [];
    public List<BaggageSummaryItemViewModel> Baggage { get; set; } = [];
}

public class MealCateringItemViewModel
{
    public string MealOption { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Revenue { get; set; }
}

public class BaggageSummaryItemViewModel
{
    public string BaggageOption { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class SeatInventoryRowViewModel
{
    public int RowNumber { get; set; }
    public bool IsExitRow { get; set; }
    public List<SeatInventoryItemViewModel> Seats { get; set; } = [];
}

public class SeatInventoryItemViewModel
{
    public int Id { get; set; }
    public int AircraftId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public int RowNumber { get; set; }
    public string ColumnLetter { get; set; } = string.Empty;
    public SeatClass SeatClass { get; set; }
    public decimal BasePriceMultiplier { get; set; } = 1.0m;
    public decimal Price { get; set; }
    public SeatStatus Status { get; set; } = SeatStatus.Available;

    public bool IsWindow { get; set; }
    public bool IsAisle { get; set; }
    public bool IsExitRow { get; set; }

    public string? PassengerName { get; set; }
    public string? PnrCode { get; set; }
    public string? BlockReason { get; set; }
    public string? BlockedBy { get; set; }
}

public class BlockSeatViewModel
{
    public int FlightId { get; set; }
    public int SeatId { get; set; }
    public string? Reason { get; set; }
}
