using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Aircraft;

public class AircraftSeatTemplateDto
{
    public int AircraftId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string TailNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string AirlineCode { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public IReadOnlyList<SeatTemplateItemDto> Seats { get; set; } = [];
}

public class SeatTemplateItemDto
{
    public int Id { get; set; }
    public int AircraftId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public int RowNumber { get; set; }
    public string ColumnLetter { get; set; } = string.Empty;
    public SeatClass SeatClass { get; set; }
    public decimal BasePriceMultiplier { get; set; }
    public bool IsWindow { get; set; }
    public bool IsAisle { get; set; }
    public bool IsExitRow { get; set; }
}
