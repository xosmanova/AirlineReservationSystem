using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Domain.Entities;

/// <summary>
/// Passenger flight and service experience review subject to administrator moderation.
/// </summary>
public class Review : BaseEntity
{
    public string PassengerName { get; set; } = string.Empty;
    public string? FlightNumber { get; set; }
    public int Rating { get; set; } = 5;
    public string Comment { get; set; } = string.Empty;
    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;
    public DateTime? ModeratedAtUtc { get; set; }
    public string? ModeratorNotes { get; set; }
}
