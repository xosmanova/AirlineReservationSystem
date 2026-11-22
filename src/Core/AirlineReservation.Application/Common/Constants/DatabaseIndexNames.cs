namespace AirlineReservation.Application.Common.Constants;

/// <summary>
/// Centralized database index and constraint names shared between EF Core configurations,
/// exception translation, and CQRS conflict handling.
/// </summary>
public static class DatabaseIndexNames
{
    public const string BookingPnrUnique = "IX_Bookings_PnrCode";
    public const string TicketFlightSeatUnique = "IX_Tickets_FlightId_SeatId";
    public const string TicketNumberUnique = "IX_Tickets_TicketNumber";
}
