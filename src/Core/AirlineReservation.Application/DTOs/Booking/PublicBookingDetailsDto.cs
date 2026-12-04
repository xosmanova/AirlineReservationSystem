namespace AirlineReservation.Application.DTOs.Booking;

/// <summary>
/// Booking view for the anonymous PNR lookup (GET /bookings/pnr/{pnr}?lastName=).
/// PNR and last name are printed on boarding passes and in e-mails, so this view leaves out
/// everything that identifies a person beyond the ticket itself: no user id, no date of birth,
/// no payment transaction reference; passport number (****4567), contact e-mail (t***@example.com)
/// and phone (+994*****4567) are masked.
/// The full <see cref="BookingDetailsDto"/> goes only to the owner and admins (GET /bookings/{id}, /bookings/my).
/// Fields are copied one by one on purpose: a field added to the full DTO never leaks here by default.
/// </summary>
public class PublicBookingDetailsDto
{
    public int Id { get; set; }
    public string PnrCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Masked: first character and domain only (t***@example.com).</summary>
    public string ContactEmail { get; set; } = string.Empty;

    /// <summary>Masked: country code and last 4 digits only (+994*****4567).</summary>
    public string ContactPhone { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public decimal? RefundAmount { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string DepartureAirportCode { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string DepartureTimeZone { get; set; } = string.Empty;
    public string ArrivalAirportCode { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public string ArrivalTimeZone { get; set; } = string.Empty;
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public string FlightStatus { get; set; } = string.Empty;
    public int? Stops { get; set; }

    public IReadOnlyList<PublicBookingTicketDto> Tickets { get; set; } = [];

    public PublicBookingPaymentDto? Payment { get; set; }
}

public class PublicBookingTicketDto
{
    public int TicketId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public int SeatId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public string SeatClass { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsCancelled { get; set; }
    public string PassengerFirstName { get; set; } = string.Empty;
    public string PassengerLastName { get; set; } = string.Empty;

    /// <summary>Masked: only the last 4 characters are shown (****4567).</summary>
    public string PassportNumber { get; set; } = string.Empty;

    public string PassengerGender { get; set; } = string.Empty;
    public string BaggageOption { get; set; } = "Standard";
    public string MealOption { get; set; } = "Standard";
}

/// <summary>Payment summary without the gateway transaction reference.</summary>
public class PublicBookingPaymentDto
{
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
