namespace AirlineReservation.Admin.Models.Common;

/// <summary>
/// Reusable view model for rendering Bootstrap pagination controls across Admin list views.
/// </summary>
public class PaginationModel
{
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalItems { get; set; }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;

    public string Action { get; set; } = "Index";
    public string Controller { get; set; } = "Home";
    public Dictionary<string, string> RouteParams { get; set; } = new();
}
