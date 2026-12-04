using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Features.Bookings;

/// <summary>
/// Mapping helper converting Booking entity graph into BookingDetailsDto.
/// </summary>
public static class BookingMappingExtensions
{
    public static BookingDetailsDto ToDetailsDto(this Booking booking)
    {
        ArgumentNullException.ThrowIfNull(booking);

        var firstTicket = booking.Tickets.FirstOrDefault();
        var flight = firstTicket?.Flight;

        return new BookingDetailsDto
        {
            Id = booking.Id,
            PnrCode = booking.PnrCode,
            UserId = booking.UserId,
            TotalAmount = booking.TotalAmount,
            Status = booking.Status.ToString(),
            ContactEmail = booking.ContactEmail,
            ContactPhone = booking.ContactPhone,
            CreatedAtUtc = booking.CreatedAt,
            RefundAmount = booking.RefundAmount,
            CancelledAtUtc = booking.CancelledAtUtc,

            FlightId = flight?.Id ?? 0,
            FlightNumber = flight?.FlightNumber ?? string.Empty,
            AirlineName = flight?.Airline?.Name ?? string.Empty,
            DepartureAirportCode = flight?.DepartureAirport?.IataCode ?? string.Empty,
            DepartureAirportName = flight?.DepartureAirport?.Name ?? string.Empty,
            DepartureCity = flight?.DepartureAirport?.City ?? string.Empty,
            DepartureTimeZone = flight?.DepartureAirport?.TimeZone ?? string.Empty,
            ArrivalAirportCode = flight?.ArrivalAirport?.IataCode ?? string.Empty,
            ArrivalAirportName = flight?.ArrivalAirport?.Name ?? string.Empty,
            ArrivalCity = flight?.ArrivalAirport?.City ?? string.Empty,
            ArrivalTimeZone = flight?.ArrivalAirport?.TimeZone ?? string.Empty,
            DepartureTimeUtc = flight?.DepartureTimeUtc ?? DateTime.MinValue,
            ArrivalTimeUtc = flight?.ArrivalTimeUtc ?? DateTime.MinValue,
            FlightStatus = flight?.Status.ToString() ?? string.Empty,
            Stops = flight?.Stops,

            Tickets = booking.Tickets.Select(t => new BookingTicketDto
            {
                TicketId = t.Id,
                TicketNumber = t.TicketNumber,
                SeatId = t.SeatId,
                SeatNumber = t.Seat?.SeatNumber ?? string.Empty,
                SeatClass = t.Seat?.SeatClass.ToString() ?? string.Empty,
                Price = t.Price,
                IsCancelled = t.IsCancelled,
                PassengerFirstName = t.Passenger?.FirstName ?? string.Empty,
                PassengerLastName = t.Passenger?.LastName ?? string.Empty,
                PassportNumber = t.Passenger?.PassportNumber ?? string.Empty,
                DateOfBirth = t.Passenger?.DateOfBirth ?? DateTime.MinValue,
                PassengerGender = t.Passenger?.Gender ?? string.Empty,
                BaggageOption = t.BaggageOption ?? "Standard",
                MealOption = t.MealOption ?? "Standard"
            }).ToList(),

            Payment = booking.Payment != null
                ? new BookingPaymentDto
                {
                    PaymentId = booking.Payment.Id,
                    Amount = booking.Payment.Amount,
                    PaymentDate = booking.Payment.PaymentDate,
                    PaymentMethod = booking.Payment.PaymentMethod,
                    TransactionReference = booking.Payment.TransactionReference,
                    Status = booking.Payment.Status.ToString()
                }
                : null
        };
    }

    /// <summary>
    /// Anonymous PNR view. Starts from the full mapping but copies only the allowed fields:
    /// no UserId, DateOfBirth or TransactionReference; passport number, contact e-mail and phone are masked.
    /// </summary>
    public static PublicBookingDetailsDto ToPublicDetailsDto(this Booking booking)
    {
        var full = booking.ToDetailsDto();

        return new PublicBookingDetailsDto
        {
            Id = full.Id,
            PnrCode = full.PnrCode,
            TotalAmount = full.TotalAmount,
            Status = full.Status,
            ContactEmail = ContactMaskHelper.MaskEmail(full.ContactEmail),
            ContactPhone = ContactMaskHelper.MaskPhone(full.ContactPhone),
            CreatedAtUtc = full.CreatedAtUtc,
            RefundAmount = full.RefundAmount,
            CancelledAtUtc = full.CancelledAtUtc,

            FlightId = full.FlightId,
            FlightNumber = full.FlightNumber,
            AirlineName = full.AirlineName,
            DepartureAirportCode = full.DepartureAirportCode,
            DepartureAirportName = full.DepartureAirportName,
            DepartureCity = full.DepartureCity,
            DepartureTimeZone = full.DepartureTimeZone,
            ArrivalAirportCode = full.ArrivalAirportCode,
            ArrivalAirportName = full.ArrivalAirportName,
            ArrivalCity = full.ArrivalCity,
            ArrivalTimeZone = full.ArrivalTimeZone,
            DepartureTimeUtc = full.DepartureTimeUtc,
            ArrivalTimeUtc = full.ArrivalTimeUtc,
            FlightStatus = full.FlightStatus,
            Stops = full.Stops,

            Tickets = full.Tickets.Select(t => new PublicBookingTicketDto
            {
                TicketId = t.TicketId,
                TicketNumber = t.TicketNumber,
                SeatId = t.SeatId,
                SeatNumber = t.SeatNumber,
                SeatClass = t.SeatClass,
                Price = t.Price,
                IsCancelled = t.IsCancelled,
                PassengerFirstName = t.PassengerFirstName,
                PassengerLastName = t.PassengerLastName,
                PassportNumber = PassportNumberHelper.Mask(t.PassportNumber),
                PassengerGender = t.PassengerGender,
                BaggageOption = t.BaggageOption,
                MealOption = t.MealOption
            }).ToList(),

            Payment = full.Payment is null
                ? null
                : new PublicBookingPaymentDto
                {
                    Amount = full.Payment.Amount,
                    PaymentDate = full.Payment.PaymentDate,
                    PaymentMethod = full.Payment.PaymentMethod,
                    Status = full.Payment.Status
                }
        };
    }

    public static AdminBookingDto ToAdminDto(this Booking booking)
    {
        ArgumentNullException.ThrowIfNull(booking);

        var firstTicket = booking.Tickets.FirstOrDefault();
        var flight = firstTicket?.Flight;

        var passengerNames = string.Join(", ", booking.Tickets
            .Select(t => $"{t.Passenger?.FirstName} {t.Passenger?.LastName}".Trim())
            .Where(n => !string.IsNullOrEmpty(n))
            .Distinct());

        return new AdminBookingDto
        {
            Id = booking.Id,
            PnrCode = booking.PnrCode,
            UserId = booking.UserId,
            ContactEmail = booking.ContactEmail,
            ContactPhone = booking.ContactPhone,
            TotalAmount = booking.TotalAmount,
            Status = booking.Status.ToString(),
            CreatedAtUtc = booking.CreatedAt,
            RefundAmount = booking.RefundAmount,
            CancelledAtUtc = booking.CancelledAtUtc,

            FlightId = flight?.Id ?? 0,
            FlightNumber = flight?.FlightNumber ?? string.Empty,
            AirlineName = flight?.Airline?.Name ?? string.Empty,
            DepartureAirportCode = flight?.DepartureAirport?.IataCode ?? string.Empty,
            DepartureAirportName = flight?.DepartureAirport?.Name ?? string.Empty,
            DepartureCity = flight?.DepartureAirport?.City ?? string.Empty,
            ArrivalAirportCode = flight?.ArrivalAirport?.IataCode ?? string.Empty,
            ArrivalAirportName = flight?.ArrivalAirport?.Name ?? string.Empty,
            ArrivalCity = flight?.ArrivalAirport?.City ?? string.Empty,
            DepartureTimeUtc = flight?.DepartureTimeUtc ?? DateTime.MinValue,
            ArrivalTimeUtc = flight?.ArrivalTimeUtc ?? DateTime.MinValue,

            PassengerCount = booking.Tickets.Count,
            PassengerNames = passengerNames,
            PaymentStatus = booking.Payment?.Status.ToString(),
            PaymentMethod = booking.Payment?.PaymentMethod
        };
    }
}
