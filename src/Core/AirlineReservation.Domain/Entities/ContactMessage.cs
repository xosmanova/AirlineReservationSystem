using AirlineReservation.Domain.Common;

namespace AirlineReservation.Domain.Entities;

/// <summary>
/// Message sent from the public contact form; read and managed by administrators.
/// The submission time is <see cref="BaseEntity.CreatedAt"/> (UTC).
/// </summary>
public class ContactMessage : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const int SubjectMaxLength = 20;
    public const int MessageMaxLength = 2000;

    public string Name { get; set; } = string.Empty;

    /// <summary>Trimmed and lower-cased.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>One of <see cref="ContactSubjects.All"/>.</summary>
    public string Subject { get; set; } = ContactSubjects.Other;

    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}

/// <summary>
/// Allowed contact subjects. Values match the client form's option values.
/// </summary>
public static class ContactSubjects
{
    public const string Booking = "booking";
    public const string Seats = "seats";
    public const string Baggage = "baggage";
    public const string Payment = "payment";
    public const string Refund = "refund";
    public const string Ticket = "ticket";
    public const string Other = "other";

    public static readonly IReadOnlyList<string> All = [Booking, Seats, Baggage, Payment, Refund, Ticket, Other];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
