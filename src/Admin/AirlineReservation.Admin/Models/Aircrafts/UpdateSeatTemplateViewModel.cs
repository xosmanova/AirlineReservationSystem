using System.ComponentModel.DataAnnotations;

namespace AirlineReservation.Admin.Models.Aircrafts;

public class UpdateSingleSeatViewModel
{
    public int AircraftId { get; set; }
    public int SeatId { get; set; }
    public SeatClass SeatClass { get; set; }
    [Range(0.5, 10.0, ErrorMessage = "Çarpan 0.5 ilə 10.0 arasında olmalıdır.")]
    public decimal BasePriceMultiplier { get; set; } = 1.0m;
    public bool IsExitRow { get; set; }
}

public class UpdateRowSeatsViewModel
{
    public int AircraftId { get; set; }

    [Display(Name = "Başlanğıc sıra")]
    [Range(1, 100, ErrorMessage = "Sıra 1 ilə 100 arasında olmalıdır.")]
    public int FromRow { get; set; }

    [Display(Name = "Bitmə sırası")]
    [Range(1, 100, ErrorMessage = "Sıra 1 ilə 100 arasında olmalıdır.")]
    public int ToRow { get; set; }

    [Display(Name = "Kabin Sinfi")]
    public SeatClass SeatClass { get; set; }

    [Display(Name = "Qiymət Çarpanı")]
    [Range(0.5, 10.0, ErrorMessage = "Çarpan 0.5 ilə 10.0 arasında olmalıdır.")]
    public decimal BasePriceMultiplier { get; set; } = 1.0m;

    [Display(Name = "Çıxış Sırası (Exit Row)")]
    public bool? IsExitRow { get; set; }
}
