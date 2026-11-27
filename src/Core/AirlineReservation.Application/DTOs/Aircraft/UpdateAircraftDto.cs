namespace AirlineReservation.Application.DTOs.Aircraft;

public class UpdateAircraftDto
{
    public string Model { get; set; } = string.Empty;
    public string TailNumber { get; set; } = string.Empty;
    public int AirlineId { get; set; }
}
