namespace AirlineReservation.Admin.Models.Routes;

public class RouteItemViewModel
{
    public int DepartureAirportId { get; set; }
    public string DepartureAirportIata { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;

    public int ArrivalAirportId { get; set; }
    public string ArrivalAirportIata { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;

    public int FlightCount { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal MinPrice { get; set; }
    public decimal MaxPrice { get; set; }
}
