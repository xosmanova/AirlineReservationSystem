namespace AirlineReservation.Admin.Models.Reviews;

public class ReviewAdminViewModel
{
    public int Id { get; set; }
    public string PassengerName { get; set; } = string.Empty;
    public string? FlightNumber { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ModeratedAtUtc { get; set; }
    public string? ModeratorNotes { get; set; }
}

public class ReviewListViewModel
{
    public IReadOnlyList<ReviewAdminViewModel> Reviews { get; set; } = [];
    public string? SelectedStatus { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int RejectedCount { get; set; }
}
