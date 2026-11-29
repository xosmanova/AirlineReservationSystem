using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Models.Bookings;

/// <summary>
/// View model for the Bookings index page with filters and pagination.
/// </summary>
public class BookingsIndexViewModel
{
    public List<AdminBookingItemViewModel> Bookings { get; set; } = [];
    public string? Search { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public PaginationModel Pagination { get; set; } = new();
}
