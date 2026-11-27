namespace AirlineReservation.Application.DTOs.Seat;

public class FlightSeatBlockDto
{
    public int Id { get; set; }
    public int FlightId { get; set; }
    public int SeatId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? BlockedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BlockSeatRequestDto
{
    public string? Reason { get; set; }
}
