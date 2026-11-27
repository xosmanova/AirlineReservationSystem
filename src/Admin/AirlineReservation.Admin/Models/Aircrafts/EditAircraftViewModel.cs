using System.ComponentModel.DataAnnotations;
using AirlineReservation.Admin.Models.Airlines;

namespace AirlineReservation.Admin.Models.Aircrafts;

public class EditAircraftViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Təyyarə modeli mütləqdir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Model 2 ilə 100 simvol arasında olmalıdır.")]
    [Display(Name = "Təyyarə Modeli")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "Quyruq nömrəsi mütləqdir.")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Quyruq nömrəsi 3 ilə 20 simvol arasında olmalıdır.")]
    [Display(Name = "Qeydiyyat / Quyruq Nömrəsi")]
    public string TailNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aviaşirkət seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün aviaşirkət seçin.")]
    [Display(Name = "Daşıyıcı Aviaşirkət")]
    public int AirlineId { get; set; }

    [Display(Name = "Mövcud Oturacaq Tutumu")]
    public int TotalSeats { get; set; }

    public List<AirlineItemViewModel> AvailableAirlines { get; set; } = [];
}
