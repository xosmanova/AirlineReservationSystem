namespace AirlineReservation.Application.DTOs.Booking;

public class BoardingPassPdfDto
{
    public byte[] FileBytes { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
}
