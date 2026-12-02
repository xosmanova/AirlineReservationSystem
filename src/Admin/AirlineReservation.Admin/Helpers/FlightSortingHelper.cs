using AirlineReservation.Admin.Models.Flights;

namespace AirlineReservation.Admin.Helpers;

/// <summary>
/// Shared flight sorting helper ordering upcoming flights soonest-first and past flights at the end.
/// </summary>
public static class FlightSortingHelper
{
    public static List<FlightItemViewModel> SortUpcomingFirst(
        IEnumerable<FlightItemViewModel> flights,
        DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        return flights
            .OrderBy(f => f.DepartureTimeUtc >= now ? 0 : 1)
            .ThenBy(f => f.DepartureTimeUtc >= now ? f.DepartureTimeUtc.Ticks : -f.DepartureTimeUtc.Ticks)
            .ThenBy(f => f.Id)
            .ToList();
    }
}
