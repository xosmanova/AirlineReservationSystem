namespace AirlineReservation.Application.Common.Models;

/// <summary>
/// Machine-readable codes returned in <see cref="ApiResponse.Code"/> / <see cref="ApiResponse{T}.Code"/>.
/// Clients pick a translation by code; <c>message</c> stays as a human-readable fallback.
/// Codes are part of the API contract: add new ones, do not rename existing ones.
/// </summary>
public static class ApiCodes
{
    // Generic, by HTTP status (used when a more specific code is not given)
    public const string BadRequest = "BAD_REQUEST";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string RateLimited = "RATE_LIMITED";
    public const string UpstreamError = "UPSTREAM_ERROR";
    public const string InternalError = "INTERNAL_ERROR";

    // Auth
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string EmailTaken = "EMAIL_TAKEN";

    // Checkout
    public const string FlightNotSellable = "FLIGHT_NOT_SELLABLE";
    public const string SeatNotOnFlight = "SEAT_NOT_ON_FLIGHT";
    public const string SeatTaken = "SEAT_TAKEN";
    public const string SeatBlocked = "SEAT_BLOCKED";
    public const string HoldMismatch = "HOLD_MISMATCH";
    public const string HoldExpired = "HOLD_EXPIRED";
    public const string PromoInvalid = "PROMO_INVALID";
    public const string PriceChanged = "PRICE_CHANGED";
    public const string PassportConflict = "PASSPORT_CONFLICT";
    public const string PaymentDeclined = "PAYMENT_DECLINED";
    public const string PaymentStatusUnknown = "PAYMENT_STATUS_UNKNOWN";

    // Cancellation (also returned as CancelBookingPreviewDto.ReasonCode)
    public const string CancellationNotAllowed = "CANCELLATION_NOT_ALLOWED";
    public const string BookingAlreadyCancelled = "BOOKING_ALREADY_CANCELLED";
    public const string RefundTierOver30Days = "REFUND_TIER_30D_PLUS";
    public const string RefundTier20To30Days = "REFUND_TIER_20_30D";
    public const string RefundTier14To20Days = "REFUND_TIER_14_20D";
    public const string RefundTier7To14Days = "REFUND_TIER_7_14D";
    public const string RefundTier1To7Days = "REFUND_TIER_1_7D";
    public const string RefundTierWithin24Hours = "REFUND_TIER_24H";

    // Reviews
    public const string ReviewSubmitted = "REVIEW_SUBMITTED";
}
