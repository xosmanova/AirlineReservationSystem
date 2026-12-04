using System.ComponentModel.DataAnnotations;
using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Aircraft;

public class UpdateSeatTemplateDto
{
    [Required]
    public int SeatId { get; set; }

    [Required]
    public SeatClass SeatClass { get; set; }

    [Range(0.5, 10.0, ErrorMessage = "Baza qiymət çarpanı 0.5 ilə 10.0 arasında olmalıdır.")]
    public decimal BasePriceMultiplier { get; set; } = 1.0m;

    public bool IsExitRow { get; set; }
}

public class UpdateRowSeatsDto
{
    [Range(1, 100)]
    public int FromRow { get; set; }

    [Range(1, 100)]
    public int ToRow { get; set; }

    [Required]
    public SeatClass SeatClass { get; set; }

    [Range(0.5, 10.0, ErrorMessage = "Baza qiymət çarpanı 0.5 ilə 10.0 arasında olmalıdır.")]
    public decimal BasePriceMultiplier { get; set; } = 1.0m;

    public bool? IsExitRow { get; set; }
}
