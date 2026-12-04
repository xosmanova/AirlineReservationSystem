namespace AirlineReservation.Admin.Models.Bookings;

/// <summary>
/// Container matching API's PagedResult for booking items.
/// </summary>
public class PagedBookingsViewModel
{
    public List<AdminBookingItemViewModel> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
