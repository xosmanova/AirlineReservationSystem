namespace AirlineReservation.Application.DTOs.Contact;

/// <summary>
/// Payload of the public contact form.
/// </summary>
public class CreateContactMessageDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Contact message as shown to administrators.
/// </summary>
public class ContactMessageDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}

/// <summary>
/// Minimal confirmation returned to the anonymous sender (no stored data echoed back).
/// </summary>
public class ContactMessageReceiptDto
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Number of unread contact messages (admin sidebar badge).
/// </summary>
public class ContactUnreadCountDto
{
    public int UnreadCount { get; set; }
}
