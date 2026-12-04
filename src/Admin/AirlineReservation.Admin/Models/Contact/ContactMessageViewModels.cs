using System.Text.Json.Serialization;
using AirlineReservation.Admin.Helpers;

namespace AirlineReservation.Admin.Models.Contact;

/// <summary>API: ContactMessageDto. Field names must match (Admin.Tests/Contracts).</summary>
public class ContactMessageItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAtUtc { get; set; }

    [JsonIgnore]
    public DateTime CreatedAtBaku => BakuTime.FromUtc(CreatedAtUtc);

    [JsonIgnore]
    public DateTime? ReadAtBaku => ReadAtUtc.HasValue ? BakuTime.FromUtc(ReadAtUtc.Value) : null;

    [JsonIgnore]
    public string SubjectDisplay => ContactSubjectDisplay.Get(Subject);
}

/// <summary>API: PagedResult&lt;ContactMessageDto&gt;.</summary>
public class PagedContactMessagesViewModel
{
    public List<ContactMessageItemViewModel> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

/// <summary>API: ContactUnreadCountDto.</summary>
public class ContactUnreadCountViewModel
{
    public int UnreadCount { get; set; }
}

/// <summary>Page model of the inbox (not an API contract).</summary>
public class ContactMessagesIndexViewModel
{
    public PagedContactMessagesViewModel Messages { get; set; } = new();
    public bool UnreadOnly { get; set; }
    public int? UnreadCount { get; set; }
}
