namespace AirlineReservation.Application.DTOs.Airport;

public class UpdateAirportDto
{
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public string? Aliases { get; set; }
}
