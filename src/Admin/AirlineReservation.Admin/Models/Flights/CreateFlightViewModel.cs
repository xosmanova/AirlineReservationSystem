using System.ComponentModel.DataAnnotations;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;

namespace AirlineReservation.Admin.Models.Flights;

public class CreateFlightViewModel
{
    [Required(ErrorMessage = "Uçuş nömrəsi mütləqdir.")]
    [StringLength(15, MinimumLength = 3, ErrorMessage = "Uçuş nömrəsi 3 ilə 15 simvol arasında olmalıdır.")]
    [RegularExpression("^[A-Za-z0-9]{2,3}-[0-9]{1,5}$", ErrorMessage = "Uçuş nömrəsi standart formatda olmalıdır (Məs: J2-075, TK-338).")]
    [Display(Name = "Uçuş Nömrəsi")]
    public string FlightNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aviaşirkət seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün aviaşirkət seçin.")]
    [Display(Name = "Daşıyıcı Aviaşirkət")]
    public int AirlineId { get; set; }

    [Required(ErrorMessage = "Təyyarə seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün təyyarə seçin.")]
    [Display(Name = "Təyin Edilmiş Təyyarə")]
    public int AircraftId { get; set; }

    [Required(ErrorMessage = "Qalxış hava limanı seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün qalxış hava limanı seçin.")]
    [Display(Name = "Qalxış Limanı (Origin)")]
    public int DepartureAirportId { get; set; }

    [Required(ErrorMessage = "Eniş hava limanı seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün eniş hava limanı seçin.")]
    [Display(Name = "Eniş Limanı (Destination)")]
    public int ArrivalAirportId { get; set; }

    [Required(ErrorMessage = "Qalxış vaxtı mütləqdir.")]
    [Display(Name = "Qalxış Vaxtı (Yerli / UTC)")]
    public DateTime DepartureTime { get; set; } = DateTime.UtcNow.AddDays(1).Date.AddHours(10);

    [Required(ErrorMessage = "Eniş vaxtı mütləqdir.")]
    [Display(Name = "Eniş Vaxtı (Yerli / UTC)")]
    public DateTime ArrivalTime { get; set; } = DateTime.UtcNow.AddDays(1).Date.AddHours(13);

    [Required(ErrorMessage = "Baza bilet qiyməti mütləqdir.")]
    [Range(1, 50000, ErrorMessage = "Qiymət 1 ilə 50,000 AZN arasında olmalıdır.")]
    [Display(Name = "Baza Bilet Qiyməti (AZN)")]
    public decimal BasePrice { get; set; } = 150.00m;

    [Range(0, 5, ErrorMessage = "Dayanacaq sayı 0 ilə 5 arasında olmalıdır.")]
    [Display(Name = "Dayanacaq Sayı (0 = Birbaşa)")]
    public int Stops { get; set; } = 0;

    // Dropdown collections
    public List<AirlineItemViewModel> AvailableAirlines { get; set; } = [];
    public List<AircraftItemViewModel> AvailableAircrafts { get; set; } = [];
    public List<AirportItemViewModel> AvailableAirports { get; set; } = [];
}
