using AirlineReservation.Admin.Models.Flights;

namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Shared badge styling for flight statuses (list and edit pages).
/// </summary>
public static class FlightStatusDisplay
{
    public static string BadgeClass(FlightStatus status) => status switch
    {
        FlightStatus.Scheduled => "bg-primary-subtle text-primary border-primary-subtle",
        FlightStatus.Delayed => "bg-warning-subtle text-warning-emphasis border-warning-subtle",
        FlightStatus.Boarding => "bg-info-subtle text-info-emphasis border-info-subtle",
        FlightStatus.Departed => "bg-secondary-subtle text-secondary border-secondary-subtle",
        FlightStatus.Landed => "bg-success-subtle text-success border-success-subtle",
        FlightStatus.Cancelled => "bg-danger-subtle text-danger border-danger-subtle",
        _ => "bg-light text-dark"
    };
}
