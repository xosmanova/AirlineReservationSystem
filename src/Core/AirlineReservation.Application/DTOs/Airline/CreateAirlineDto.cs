namespace AirlineReservation.Application.DTOs.Airline;

public class CreateAirlineDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}
