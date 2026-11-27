using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Application.DTOs.Flight;

public class BulkCreateFlightsDto
{
    [Required]
    [RegularExpression(@"^[A-Z0-9]{2,3}-[0-9]{1,5}$", ErrorMessage = "Reys nömrəsi düzgün formatda olmalıdır (məs: J2-075, TK-338).")]
    public string FlightNumber { get; set; } = string.Empty;

    [Required]
    public int AirlineId { get; set; }

    [Required]
    public int AircraftId { get; set; }

    [Required]
    public int DepartureAirportId { get; set; }

    [Required]
    public int ArrivalAirportId { get; set; }

    [Required]
    public TimeSpan DepartureTimeOfDay { get; set; }

    [Range(30, 1440, ErrorMessage = "Uçuş müddəti 30 ilə 1440 dəqiqə arasında olmalıdır.")]
    public int DurationMinutes { get; set; } = 120;

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }

    public List<DayOfWeek> DaysOfWeek { get; set; } = [];

    [Range(1, 100000, ErrorMessage = "Baza qiyməti müsbət olmalıdır.")]
    public decimal BasePrice { get; set; }

    [Range(0, 5, ErrorMessage = "Dayanacaq sayı 0 ilə 5 arasında ola bilər.")]
    public int Stops { get; set; } = 0;
}
