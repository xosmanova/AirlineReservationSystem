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

    /// <summary>
    /// Current status, shown read-only. It is not sent with the edit form:
    /// status changes go through the separate status form (/status) or the cancel button (/cancel).
    /// </summary>
    [Display(Name = "Uçuş Statusu")]
    public FlightStatus Status { get; set; }

    /// <summary>From the API (FlightDto.AllowedNextStatuses); drives the status dropdown and the cancel button.</summary>
    public List<FlightStatus> AllowedNextStatuses { get; set; } = [];

    /// <summary>From the API: false once boarding starts, then the details form is read-only.</summary>
    public bool CanEditDetails { get; set; }

    public bool CanCancel => AllowedNextStatuses.Contains(FlightStatus.Cancelled);

    /// <summary>Dropdown options: cancellation is excluded because it has its own button (with refunds).</summary>
    public IEnumerable<FlightStatus> SelectableNextStatuses => AllowedNextStatuses.Where(s => s != FlightStatus.Cancelled);

    public List<AircraftItemViewModel> AvailableAircrafts { get; set; } = [];
}
