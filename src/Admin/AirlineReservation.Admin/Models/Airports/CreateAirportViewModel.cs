using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Admin.Models.Airports;

public class CreateAirportViewModel
{
    [Required(ErrorMessage = "IATA kodu mütləqdir.")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "IATA kodu dəqiq 3 hərf olmalıdır.")]
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "IATA kodu yalnız 3 latın hərfindən ibarət olmalıdır.")]
    [Display(Name = "IATA Kodu")]
    public string IataCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hava limanının adı mütləqdir.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Ad 2 ilə 150 simvol arasında olmalıdır.")]
    [Display(Name = "Hava Limanının Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şəhər adı mütləqdir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Şəhər adı 2 ilə 100 simvol arasında olmalıdır.")]
    [Display(Name = "Şəhər")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ölkə adı mütləqdir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ölkə adı 2 ilə 100 simvol arasında olmalıdır.")]
    [Display(Name = "Ölkə")]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saat qurşağı mütləqdir.")]
    [StringLength(50, ErrorMessage = "Saat qurşağı 50 simvoldan çox ola bilməz.")]
    [Display(Name = "Saat Qurşağı (Məs: UTC+4, Asia/Baku)")]
    public string TimeZone { get; set; } = "UTC+4";

    [StringLength(500, ErrorMessage = "Axtarış alias-ları 500 simvoldan çox ola bilməz.")]
    [Display(Name = "Axtarış Alias-ları (Vergüllə ayrılmış)")]
    public string? Aliases { get; set; }
}
