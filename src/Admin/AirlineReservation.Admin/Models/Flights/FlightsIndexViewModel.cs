using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Models.Flights;

public class FlightsIndexViewModel
{
    public List<FlightItemViewModel> Flights { get; set; } = [];
    public List<AirportItemViewModel> AvailableAirports { get; set; } = [];

    public string? Search { get; set; }
    public string? Origin { get; set; }
    public string? Destination { get; set; }
    public FlightStatus? Status { get; set; }

    public PaginationModel Pagination { get; set; } = new();
}
