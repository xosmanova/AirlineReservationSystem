using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Admin.Models.Airlines;

public class EditAirlineViewModel
{
    public int Id { get; set; }

    [Display(Name = "Aviaşirkət Kodu")]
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
