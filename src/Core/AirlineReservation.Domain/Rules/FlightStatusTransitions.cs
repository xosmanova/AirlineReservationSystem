using System.Collections.ObjectModel;
using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Domain.Rules;

/// <summary>
/// The single source of truth for flight status changes.
/// <code>
/// Scheduled -> Delayed, Boarding, Cancelled
/// Delayed   -> Scheduled, Boarding, Cancelled
/// Boarding  -> Delayed, Departed, Cancelled
/// Departed  -> Landed
/// Landed, Cancelled: final
/// </code>
/// A change to the same status is not a transition. No time-based checks are made here.
/// </summary>
public static class FlightStatusTransitions
{
    private static readonly IReadOnlyList<FlightStatus> None = Array.Empty<FlightStatus>();

    private static readonly IReadOnlyDictionary<FlightStatus, IReadOnlyList<FlightStatus>> Allowed =
        new Dictionary<FlightStatus, IReadOnlyList<FlightStatus>>
        {
            [FlightStatus.Scheduled] = Of(FlightStatus.Delayed, FlightStatus.Boarding, FlightStatus.Cancelled),
            [FlightStatus.Delayed] = Of(FlightStatus.Scheduled, FlightStatus.Boarding, FlightStatus.Cancelled),
            [FlightStatus.Boarding] = Of(FlightStatus.Delayed, FlightStatus.Departed, FlightStatus.Cancelled),
            [FlightStatus.Departed] = Of(FlightStatus.Landed),
            [FlightStatus.Landed] = None,
            [FlightStatus.Cancelled] = None
        };

    /// <summary>Statuses from which a flight can still be cancelled.</summary>
    public static IReadOnlyList<FlightStatus> CancellableFrom { get; } =
        Allowed.Where(kv => kv.Value.Contains(FlightStatus.Cancelled)).Select(kv => kv.Key).ToArray().AsReadOnly();

    /// <summary>Statuses the flight may move to next (empty for final statuses and unknown values).</summary>
    public static IReadOnlyList<FlightStatus> AllowedFrom(FlightStatus current) =>
        Allowed.TryGetValue(current, out var next) ? next : None;

    public static bool CanTransition(FlightStatus from, FlightStatus to) => AllowedFrom(from).Contains(to);

    public static bool IsFinal(FlightStatus status) => AllowedFrom(status).Count == 0;

    /// <summary>Aircraft, times and price may be edited only before boarding starts.</summary>
    public static bool AllowsDetailsEdit(FlightStatus status) =>
        status is FlightStatus.Scheduled or FlightStatus.Delayed;

    private static ReadOnlyCollection<FlightStatus> Of(params FlightStatus[] statuses) => Array.AsReadOnly(statuses);
}
