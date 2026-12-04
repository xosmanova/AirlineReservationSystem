namespace AirlineReservation.Admin.Models.Aircrafts;

public class AircraftItemViewModel
{
    public int Id { get; set; }
    public string Model { get; set; } = string.Empty;
    public string TailNumber { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public int AirlineId { get; set; }
    public string AirlineName { get; set; } = string.Empty;
    public string AirlineCode { get; set; } = string.Empty;
}
