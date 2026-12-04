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

    /// <summary>
    /// Masks a passport number for public views: "****" plus the last 4 characters ("C12345678" -> "****5678").
    /// The prefix is always 4 stars so the real length is not revealed; numbers of 4 characters
    /// or fewer are masked completely, otherwise the "last 4" would be the whole number.
    /// </summary>
    public static string Mask(string? passportNumber)
    {
        const string stars = "****";
        var normalized = Normalize(passportNumber);

        if (normalized.Length == 0)
        {
            return string.Empty;
        }

        return normalized.Length <= 4 ? stars : stars + normalized[^4..];
    }
}
