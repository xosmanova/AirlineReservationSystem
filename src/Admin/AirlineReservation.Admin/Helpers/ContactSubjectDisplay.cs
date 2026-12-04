namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Azerbaijani labels for contact subjects (same wording as the client form / FAQ categories).
/// </summary>
public static class ContactSubjectDisplay
{
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["booking"] = "Axtarış və bron",
        ["seats"] = "Oturacaq",
        ["baggage"] = "Baqaj və yemək",
        ["payment"] = "Ödəniş və qiymət",
        ["refund"] = "Ləğv və qaytarma",
        ["ticket"] = "Biletim",
        ["other"] = "Digər"
    };

    public static IReadOnlyCollection<string> KnownSubjects => Labels.Keys.ToList();

    /// <summary>Unknown values are shown as-is so nothing is hidden.</summary>
    public static string Get(string? subject)
        => subject is not null && Labels.TryGetValue(subject, out var label) ? label : subject ?? string.Empty;
}
