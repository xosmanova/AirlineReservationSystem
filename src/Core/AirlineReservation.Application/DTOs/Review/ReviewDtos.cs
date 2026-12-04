using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Review;

/// <summary>
/// Passenger review view model for landing page and admin list.
/// </summary>
public class ReviewDto
{
    public int Id { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? FlightNumber { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ModeratedAtUtc { get; set; }
    public string? ModeratorNotes { get; set; }
}

/// <summary>
/// Payload to create a passenger review.
/// </summary>
public class CreateReviewDto
{
    public string PassengerName { get; set; } = string.Empty;
    public string? FlightNumber { get; set; }
    public int Rating { get; set; } = 5;
    public string Comment { get; set; } = string.Empty;
}

/// <summary>
/// Payload for administrator moderation of a review.
/// </summary>
public class ModerateReviewDto
{
    public ReviewStatus Status { get; set; } = ReviewStatus.Approved;
    public string? ModeratorNotes { get; set; }
}
