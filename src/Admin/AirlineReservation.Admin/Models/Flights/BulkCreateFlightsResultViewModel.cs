namespace AirlineReservation.Admin.Models.Flights;

public class BulkCreateFlightsResultViewModel
{
    public int TotalRequestedDates { get; set; }
    public int CreatedFlightsCount { get; set; }
    public int SkippedConflictsCount { get; set; }
    public List<string> SkippedReasons { get; set; } = [];
    public List<FlightItemViewModel> CreatedFlights { get; set; } = [];
}
