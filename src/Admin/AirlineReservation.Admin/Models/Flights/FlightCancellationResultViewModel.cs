namespace AirlineReservation.Admin.Models.Flights;

public class FlightCancellationResultViewModel
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public int CancelledBookingsCount { get; set; }
    public decimal TotalRefundedAmount { get; set; }
    public DateTime CancelledAtUtc { get; set; }

    /// <summary>Bookings whose refund failed at the payment gateway (payment status RefundFailed).</summary>
    public int RefundFailedCount { get; set; }
}
