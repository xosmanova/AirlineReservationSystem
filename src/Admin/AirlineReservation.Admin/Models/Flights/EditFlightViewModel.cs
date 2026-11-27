using System.ComponentModel.DataAnnotations;
using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;

namespace AirlineReservation.Admin.Models.Flights;

public class EditFlightViewModel
{
    public int Id { get; set; }

    [Display(Name = "Uçuş Nömrəsi")]
    public string FlightNumber { get; set; } = string.Empty;

    public string AirlineName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;

    [Required(ErrorMessage = "Təyyarə seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün təyyarə seçin.")]
    [Display(Name = "Təyin Edilmiş Təyyarə")]
    public int AircraftId { get; set; }

    [Required(ErrorMessage = "Qalxış vaxtı mütləqdir.")]
    [Display(Name = "Qalxış Vaxtı (UTC)")]
    public DateTime DepartureTime { get; set; }

    [Required(ErrorMessage = "Eniş vaxtı mütləqdir.")]
    [Display(Name = "Eniş Vaxtı (UTC)")]
    public DateTime ArrivalTime { get; set; }

    [Required(ErrorMessage = "Baza qiymət mütləqdir.")]
    [Range(1, 50000, ErrorMessage = "Qiymət 1 ilə 50,000 AZN arasında olmalıdır.")]
    [Display(Name = "Baza Qiymət (AZN)")]
    public decimal BasePrice { get; set; }

    [Required(ErrorMessage = "Status seçilməlidir.")]
    [Display(Name = "Uçuş Statusu")]
    public FlightStatus Status { get; set; }

    public List<AircraftItemViewModel> AvailableAircrafts { get; set; } = [];
}
