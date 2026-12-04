using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Seat;

public class FlightSeatInventoryDto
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

    public IReadOnlyList<SeatInventoryRowDto> Rows { get; set; } = [];
}

public class SeatInventoryRowDto
{
    public int RowNumber { get; set; }
    public bool IsExitRow { get; set; }
    public IReadOnlyList<SeatInventoryItemDto> Seats { get; set; } = [];
}

public class SeatInventoryItemDto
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

    // Occupied Passenger Details
    public string? PassengerName { get; set; }
    public string? PnrCode { get; set; }

    // Block Details
    public string? BlockReason { get; set; }
    public string? BlockedBy { get; set; }
}
