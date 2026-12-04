namespace AirlineReservation.Admin.Models.Aircrafts;

public class AircraftSeatTemplateViewModel
{
    public int AircraftId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string TailNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string AirlineCode { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public List<SeatTemplateItemViewModel> Seats { get; set; } = [];

    public int EconomyCount => Seats.Count(s => s.SeatClass == SeatClass.Economy);
    public int PremiumEconomyCount => Seats.Count(s => s.SeatClass == SeatClass.PremiumEconomy);
    public int BusinessCount => Seats.Count(s => s.SeatClass == SeatClass.Business);
    public int FirstCount => Seats.Count(s => s.SeatClass == SeatClass.First);
    public int MaxRow => Seats.Count > 0 ? Seats.Max(s => s.RowNumber) : 0;
    public int MinRow => Seats.Count > 0 ? Seats.Min(s => s.RowNumber) : 0;
}

public class SeatTemplateItemViewModel
{
    public int Id { get; set; }
    public int AircraftId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public int RowNumber { get; set; }
    public string ColumnLetter { get; set; } = string.Empty;
    public SeatClass SeatClass { get; set; }
    public decimal BasePriceMultiplier { get; set; }
    public bool IsWindow { get; set; }
    public bool IsAisle { get; set; }
    public bool IsExitRow { get; set; }
}
