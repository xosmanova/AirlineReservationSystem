namespace AirlineReservation.Application.DTOs.Aircraft;

public class CreateAircraftDto
{
    public string Model { get; set; } = string.Empty;
    public string TailNumber { get; set; } = string.Empty;
    public int AirlineId { get; set; }
    public int TotalRows { get; set; } = 25;
    public string LayoutType { get; set; } = "NarrowBody"; // NarrowBody or WideBody
}
