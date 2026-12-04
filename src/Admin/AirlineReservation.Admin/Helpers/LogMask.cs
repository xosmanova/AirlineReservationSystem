namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Masks personal data before it is logged. The Admin app does not reference the Application
/// layer, so this mirrors the API's e-mail mask: "admin@example.com" -> "a***@example.com".
/// </summary>
public static class LogMask
{
    public static string Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var trimmed = email.Trim();
        var at = trimmed.LastIndexOf('@');
        if (at <= 0 || at == trimmed.Length - 1)
        {
            return "***";
        }

        return trimmed[0] + "***" + trimmed[at..];
    }
}
