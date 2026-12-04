namespace AirlineReservation.Domain.Enums;

public enum PaymentStatus
{
    Pending = 1,
    Success = 2,
    Failed = 3,
    Refunded = 4,

    /// <summary>The refund is owed (booking cancelled) but the gateway reversal failed: needs manual follow-up.</summary>
    RefundFailed = 5
}
