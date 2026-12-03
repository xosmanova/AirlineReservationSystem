namespace AirlineReservation.Application.Common.Helpers;

/// <summary>
/// Centralizes passport/national ID normalization (trim, uppercase, remove internal spaces and hyphens)
/// across validation, mapping, persistence, and duplicate-booking conflict checks.
/// </summary>
public static class PassportNumberHelper
{
    public static string Normalize(string? passportNumber)
    {
        if (string.IsNullOrWhiteSpace(passportNumber))
        {
            return string.Empty;
        }

        return passportNumber
            .Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
    }
}
