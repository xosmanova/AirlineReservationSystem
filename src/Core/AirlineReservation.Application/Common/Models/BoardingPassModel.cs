namespace AirlineReservation.Application.Common.Models;

public class BoardingPassModel
{
    public string PnrCode { get; set; } = string.Empty;
    public string TicketNumber { get; set; } = string.Empty;
    public string PassengerName { get; set; } = string.Empty;
    public string PassportNumber { get; set; } = string.Empty;
    public string FlightNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string AirlineCode { get; set; } = string.Empty;
    public string AircraftModel { get; set; } = string.Empty;

    public string DepartureAirportCode { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public string DepartureTimeZone { get; set; } = string.Empty;

    public string ArrivalAirportCode { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public string ArrivalTimeZone { get; set; } = string.Empty;

    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public DateTime BoardingTimeUtc => DepartureTimeUtc.AddMinutes(-45);

    public string SeatNumber { get; set; } = string.Empty;
    public string SeatClass { get; set; } = "Economy";
    public string Gate { get; set; } = "B04";
    public string Terminal { get; set; } = "T1";
    public string BaggageOption { get; set; } = "Standard";
    public string MealOption { get; set; } = "Standard";

    public string QrCodePayload =>
        $"PNR:{PnrCode}|TICKET:{TicketNumber}|FLIGHT:{FlightNumber}|SEAT:{SeatNumber}|PASSENGER:{PassengerName}";
}
