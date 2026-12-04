namespace AirlineReservation.Application.Common.Helpers;

/// <summary>
/// Masks contact details for public (anonymous) views. Fixed-length star runs are used so the
/// masked value does not reveal how long the original was.
/// </summary>
public static class ContactMaskHelper
{
    private const string Stars = "***";
    private const string PhoneStars = "*****";

    /// <summary>"test@example.com" -> "t***@example.com". Without a valid "@" only stars are returned.</summary>
    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var trimmed = email.Trim();
        var at = trimmed.LastIndexOf('@');
        if (at <= 0 || at == trimmed.Length - 1)
        {
            return Stars;
        }

        return trimmed[0] + Stars + trimmed[at..];
    }

    /// <summary>
    /// "+994501234567" -> "+994*****4567": an international number keeps "+" and 3 digits
    /// (country code) and the last 4 digits; spaces, hyphens and brackets are ignored.
    /// Short numbers keep at most the last 4 digits, never the whole number.
    /// </summary>
    public static string MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var trimmed = phone.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            return PhoneStars;
        }

        if (trimmed.StartsWith('+') && digits.Length >= 9)
        {
            return "+" + digits[..3] + PhoneStars + digits[^4..];
        }

        return digits.Length > 6 ? PhoneStars + digits[^4..] : PhoneStars;
    }
}
