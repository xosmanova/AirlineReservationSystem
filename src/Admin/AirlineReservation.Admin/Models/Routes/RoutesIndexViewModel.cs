namespace AirlineReservation.Admin.Models.Routes;

public class RoutesIndexViewModel
{
    public IReadOnlyList<RouteItemViewModel> Routes { get; set; } = [];
    public string? Search { get; set; }
}
