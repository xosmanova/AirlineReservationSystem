using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Flight;

public class UpdateFlightStatusDto
{
    public FlightStatus Status { get; set; }
}
