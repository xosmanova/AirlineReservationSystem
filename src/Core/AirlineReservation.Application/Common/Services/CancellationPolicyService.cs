using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Domain policy service enforcing tiered refund calculations based on departure window:
/// - More than 30 days: 100% refund, 0% penalty
/// - 20 to 30 days: 80% refund, 20% penalty
/// - 14 to 20 days: 60% refund, 40% penalty
/// - 7 to 14 days: 50% refund, 50% penalty
/// - 24 hours to 7 days: 40% refund, 60% penalty
/// - Within 24 hours (less than or equal to 24h): 20% refund, 80% penalty
/// - Past or departure reached (less than or equal to 0h): Disallowed
/// </summary>
public class CancellationPolicyService : ICancellationPolicyService
{
    public CancellationCalculationResult CalculateRefund(decimal totalAmount, DateTime departureTimeUtc, DateTime nowUtc)
    {
        if (totalAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount cannot be negative.");
        }

        var depUtc = DateTime.SpecifyKind(departureTimeUtc, DateTimeKind.Utc);
        var currentUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);

        var timeUntilDeparture = depUtc - currentUtc;

        // Rule: Flight has departed or departure time is reached -> Cancellation disallowed
        if (timeUntilDeparture <= TimeSpan.Zero)
        {
            return new CancellationCalculationResult(
                CanCancel: false,
                RefundPercentage: 0m,
                RefundAmount: 0m,
                PenaltyAmount: totalAmount,
                Reason: "Flight has already departed or departure time has passed. Cancellation is no longer permitted.",
                ReasonCode: ApiCodes.CancellationNotAllowed);
        }

        decimal refundPercentage;
        string reason;
        string reasonCode;

        if (timeUntilDeparture > TimeSpan.FromDays(30))
        {
            refundPercentage = 100m;
            reason = "Cancelled more than 30 days before departure: Full refund (100%) granted.";
            reasonCode = ApiCodes.RefundTierOver30Days;
        }
        else if (timeUntilDeparture > TimeSpan.FromDays(20))
        {
            refundPercentage = 80m;
            reason = "Cancelled between 20 and 30 days before departure: 80% refund granted (20% cancellation fee).";
            reasonCode = ApiCodes.RefundTier20To30Days;
        }
        else if (timeUntilDeparture > TimeSpan.FromDays(14))
        {
            refundPercentage = 60m;
            reason = "Cancelled between 14 and 20 days before departure: 60% refund granted (40% cancellation fee).";
            reasonCode = ApiCodes.RefundTier14To20Days;
        }
        else if (timeUntilDeparture > TimeSpan.FromDays(7))
        {
            refundPercentage = 50m;
            reason = "Cancelled between 7 and 14 days before departure: 50% refund granted (50% cancellation fee).";
            reasonCode = ApiCodes.RefundTier7To14Days;
        }
        else if (timeUntilDeparture > TimeSpan.FromHours(24))
        {
            refundPercentage = 40m;
            reason = "Cancelled between 1 and 7 days before departure: 40% refund granted (60% cancellation fee).";
            reasonCode = ApiCodes.RefundTier1To7Days;
        }
        else
        {
            // Within 24 hours
            refundPercentage = 20m;
            reason = "Cancelled 24 hours or less before departure: 20% refund granted (80% cancellation fee).";
            reasonCode = ApiCodes.RefundTierWithin24Hours;
        }

        var refundAmount = Math.Round(totalAmount * (refundPercentage / 100m), 2, MidpointRounding.AwayFromZero);
        var penaltyAmount = totalAmount - refundAmount;

        return new CancellationCalculationResult(
            CanCancel: true,
            RefundPercentage: refundPercentage,
            RefundAmount: refundAmount,
            PenaltyAmount: penaltyAmount,
            Reason: reason,
            ReasonCode: reasonCode);
    }
}
