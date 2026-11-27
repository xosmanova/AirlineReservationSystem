using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Admin.Models.Airlines;

public class CreateAirlineViewModel
{
    [Required(ErrorMessage = "Aviaşirkət IATA kodu mütləqdir.")]
    [StringLength(3, MinimumLength = 2, ErrorMessage = "Kod 2 və ya 3 simvol olmalıdır.")]
    [RegularExpression("^[A-Za-z0-9]{2,3}$", ErrorMessage = "Kod yalnız latın hərfləri və ya rəqəmlərdən ibarət olmalıdır.")]
    [Display(Name = "Aviaşirkət Kodu (IATA)")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aviaşirkətin adı mütləqdir.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad 2 ilə 100 simvol arasında olmalıdır.")]
    [Display(Name = "Aviaşirkətin Adı")]
    public string Name { get; set; } = string.Empty;

    [Url(ErrorMessage = "Düzgün loqo internet linki (URL) daxil edin.")]
    [StringLength(500, ErrorMessage = "Link 500 simvoldan çox ola bilməz.")]
    [Display(Name = "Loqo URL")]
    public string? LogoUrl { get; set; }
}
