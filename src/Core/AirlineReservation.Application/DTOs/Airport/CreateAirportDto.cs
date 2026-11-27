namespace AirlineReservation.Application.DTOs.Airport;

public class CreateAirportDto
{
    public string IataCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public string? Aliases { get; set; }
}
