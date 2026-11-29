namespace AirlineReservation.Application.DTOs.Booking;

/// <summary>
/// Data transfer object for displaying booking items in the admin management dashboard.
/// </summary>
public class AdminBookingDto
{
    public int Id { get; set; }
    public string PnrCode { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public decimal? RefundAmount { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    // Flight Details
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string DepartureAirportCode { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string ArrivalAirportCode { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }

    // Passengers & Payment
    public int PassengerCount { get; set; }
    public string PassengerNames { get; set; } = string.Empty;
    public string? PaymentStatus { get; set; }
    public string? PaymentMethod { get; set; }
}
