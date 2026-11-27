using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Admin.Models.Auth;

public class LoginViewModel
{
    [Required(ErrorMessage = "E-poçt ünvanı mütləq daxil edilməlidir.")]
    [EmailAddress(ErrorMessage = "Etibarlı bir e-poçt ünvanı daxil edin.")]
    [Display(Name = "E-poçt")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifrə mütləq daxil edilməlidir.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifrə")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Məni xatırla")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
