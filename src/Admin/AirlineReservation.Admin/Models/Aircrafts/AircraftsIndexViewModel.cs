using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Models.Aircrafts;

public class AircraftsIndexViewModel
{
    public List<AircraftItemViewModel> Aircrafts { get; set; } = [];
    public List<AirlineItemViewModel> AvailableAirlines { get; set; } = [];
    public string? Search { get; set; }
    public int? AirlineId { get; set; }
    public PaginationModel Pagination { get; set; } = new();
}
