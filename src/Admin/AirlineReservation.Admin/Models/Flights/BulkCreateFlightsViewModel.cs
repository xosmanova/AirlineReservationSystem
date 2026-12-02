using System.ComponentModel.DataAnnotations;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;

namespace AirlineReservation.Admin.Models.Flights;

public class BulkCreateFlightsViewModel
{
    [Required(ErrorMessage = "Reys nömrəsi mütləqdir.")]
    [Display(Name = "Reys Nömrəsi")]
    [RegularExpression(@"^[A-Z0-9]{2,3}-[0-9]{1,5}$", ErrorMessage = "Reys nömrəsi düzgün formatda olmalıdır (məs: J2-075, TK-338).")]
    public string FlightNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aviaşirkət seçilməlidir.")]
    [Display(Name = "Aviaşirkət")]
    public int AirlineId { get; set; }

    [Required(ErrorMessage = "Təyyarə seçilməlidir.")]
    [Display(Name = "Təyyarə")]
    public int AircraftId { get; set; }

    [Required(ErrorMessage = "Qalxış hava limanı seçilməlidir.")]
    [Display(Name = "Qalxış Limanı")]
    public int DepartureAirportId { get; set; }

    [Required(ErrorMessage = "Eniş hava limanı seçilməlidir.")]
    [Display(Name = "Eniş Limanı")]
    public int ArrivalAirportId { get; set; }

    [Required(ErrorMessage = "Uçuş saatı mütləqdir.")]
    [Display(Name = "Qalxış Vaxtı (Saat, UTC)")]
    public TimeSpan DepartureTimeOfDay { get; set; } = new TimeSpan(9, 0, 0);

    [Required(ErrorMessage = "Uçuş müddəti mütləqdir.")]
    [Range(30, 1440, ErrorMessage = "Uçuş müddəti 30 ilə 1440 dəqiqə arasında olmalıdır.")]
    [Display(Name = "Uçuş Müddəti (Dəqiqə)")]
    public int DurationMinutes { get; set; } = 150;

    [Required(ErrorMessage = "Başlanğıc tarixi mütləqdir.")]
    [Display(Name = "Başlanğıc Tarixi")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));

    [Required(ErrorMessage = "Bitmə tarixi mütləqdir.")]
    [Display(Name = "Bitmə Tarixi")]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14));

    [Display(Name = "Uçuş Günləri")]
    public List<DayOfWeek> DaysOfWeek { get; set; } = [];

    [Required(ErrorMessage = "Baza qiyməti mütləqdir.")]
    [Range(1, 100000, ErrorMessage = "Baza qiyməti 1 ₼-dən çox olmalıdır.")]
    [Display(Name = "Baza Qiyməti (₼)")]
    public decimal BasePrice { get; set; } = 150;

    [Range(0, 5, ErrorMessage = "Dayanacaq sayı 0 ilə 5 arasında olmalıdır.")]
    [Display(Name = "Dayanacaq Sayı")]
    public int Stops { get; set; } = 0;

    public IReadOnlyList<AirlineItemViewModel> AvailableAirlines { get; set; } = [];
    public IReadOnlyList<AircraftItemViewModel> AvailableAircrafts { get; set; } = [];
    public IReadOnlyList<AirportItemViewModel> AvailableAirports { get; set; } = [];
}
