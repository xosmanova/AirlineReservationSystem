namespace AirlineReservation.Domain.Enums;

/// <summary>
/// Status of passenger review within the moderation pipeline.
/// </summary>
public enum ReviewStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
