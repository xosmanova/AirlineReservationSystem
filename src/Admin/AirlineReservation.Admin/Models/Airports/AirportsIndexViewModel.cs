using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Models.Airports;

public class AirportsIndexViewModel
{
    public List<AirportItemViewModel> Airports { get; set; } = [];
    public string? Search { get; set; }
    public PaginationModel Pagination { get; set; } = new();
}
