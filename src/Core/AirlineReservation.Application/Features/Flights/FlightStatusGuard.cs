using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Rules;

namespace AirlineReservation.Application.Features.Flights;

/// <summary>
/// Turns <see cref="FlightStatusTransitions"/> into 409 responses with admin-facing messages.
/// Every status writer (status endpoint, cancellation, edit) goes through here.
/// </summary>
public static class FlightStatusGuard
{
    public static void EnsureCanTransition(Flight flight, FlightStatus target)
    {
        var current = flight.Status;

        if (current == target)
        {
            throw new ConflictException(target == FlightStatus.Cancelled
                ? $"'{flight.FlightNumber}' nömrəli reys artıq ləğv edilib."
                : $"'{flight.FlightNumber}' reysi artıq '{target}' statusundadır.");
        }

        if (FlightStatusTransitions.CanTransition(current, target))
        {
            return;
        }

        if (FlightStatusTransitions.IsFinal(current))
        {
            throw new ConflictException(
                $"'{flight.FlightNumber}' reysi '{current}' statusundadır. Bu son statusdur, dəyişdirilə bilməz.");
        }

        var allowed = string.Join(", ", FlightStatusTransitions.AllowedFrom(current));
        throw new ConflictException(
            $"'{flight.FlightNumber}' reysinin statusunu '{current}' → '{target}' dəyişmək olmaz. İcazə verilən: {allowed}.");
    }

    public static void EnsureDetailsEditable(Flight flight)
    {
        if (!FlightStatusTransitions.AllowsDetailsEdit(flight.Status))
        {
            throw new ConflictException(
                $"'{flight.FlightNumber}' reysi '{flight.Status}' statusundadır. Təyyarə, vaxt və qiymət yalnız Scheduled və ya Delayed reysdə dəyişdirilə bilər.");
        }
    }

    /// <summary>The conditional update found a different status than the one checked: someone changed it meanwhile.</summary>
    public static ConflictException ChangedConcurrently(Flight flight) =>
        new($"'{flight.FlightNumber}' reysinin statusu bu arada dəyişdirilib. Səhifəni yeniləyib yenidən cəhd edin.");
}
