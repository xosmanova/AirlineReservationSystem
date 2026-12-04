using AirlineReservation.Domain.Common;

namespace AirlineReservation.Domain.Entities;

/// <summary>
/// Operational block placed on a flight seat to prevent booking or hold by passengers.
/// </summary>
public class FlightSeatBlock : BaseEntity
{
    public int FlightId { get; set; }
    public Flight Flight { get; set; } = null!;

    public int SeatId { get; set; }
    public Seat Seat { get; set; } = null!;

    public string? Reason { get; set; }
    public string? BlockedBy { get; set; }
}
