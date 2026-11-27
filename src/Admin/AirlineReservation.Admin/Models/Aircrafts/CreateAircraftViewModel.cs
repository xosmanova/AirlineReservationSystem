using System.ComponentModel.DataAnnotations;
using AirlineReservation.Admin.Models.Airlines;

namespace AirlineReservation.Admin.Models.Aircrafts;

public class CreateAircraftViewModel
{
    [Required(ErrorMessage = "Təyyarə modeli mütləqdir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Model 2 ilə 100 simvol arasında olmalıdır.")]
    [Display(Name = "Təyyarə Modeli (Məs: Airbus A320-200, Boeing 737-800)")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "Quyruq nömrəsi mütləqdir.")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Quyruq nömrəsi 3 ilə 20 simvol arasında olmalıdır.")]
    [Display(Name = "Qeydiyyat / Quyruq Nömrəsi (Məs: 4K-AZ01, TC-JHK)")]
    public string TailNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aviaşirkət seçilməlidir.")]
    [Range(1, int.MaxValue, ErrorMessage = "Düzgün aviaşirkət seçin.")]
    [Display(Name = "Daşıyıcı Aviaşirkət")]
    public int AirlineId { get; set; }

    [Required(ErrorMessage = "Sıra sayı mütləqdir.")]
    [Range(10, 60, ErrorMessage = "Sıra sayı 10 ilə 60 arasında olmalıdır.")]
    [Display(Name = "Kabin Sıra Sayı")]
    public int TotalRows { get; set; } = 25;

    [Required(ErrorMessage = "Kabin planı seçilməlidir.")]
    [Display(Name = "Kabin Sxemi")]
    public string LayoutType { get; set; } = "NarrowBody"; // NarrowBody (3-3) or WideBody (3-4-3)

    public List<AirlineItemViewModel> AvailableAirlines { get; set; } = [];
}
