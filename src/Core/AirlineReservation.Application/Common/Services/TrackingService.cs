using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Domain tracking service implementing mathematical real-time aircraft telemetry calculations:
/// Great-circle progression, bearing orientation, altitude profiles, speed, and ETA.
/// </summary>
public class TrackingService : ITrackingService
{
    public FlightTrackingDto CalculateTelemetry(Flight flight, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(flight);

        var dep = flight.DepartureAirport ?? throw new ArgumentException("Departure airport is required for tracking.", nameof(flight));
        var arr = flight.ArrivalAirport ?? throw new ArgumentException("Arrival airport is required for tracking.", nameof(flight));

        var depTimeUtc = DateTime.SpecifyKind(flight.DepartureTimeUtc, DateTimeKind.Utc);
        var arrTimeUtc = DateTime.SpecifyKind(flight.ArrivalTimeUtc, DateTimeKind.Utc);
        var currentUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);

        var totalDuration = arrTimeUtc - depTimeUtc;
        if (totalDuration <= TimeSpan.Zero)
        {
            totalDuration = TimeSpan.FromHours(2);
        }

        var elapsed = currentUtc - depTimeUtc;
        double rawFraction = (double)elapsed.Ticks / totalDuration.Ticks;
        double fraction = Math.Clamp(rawFraction, 0.0, 1.0);

        string trackingStatus;
        if (flight.Status == FlightStatus.Cancelled)
        {
            trackingStatus = "Cancelled";
        }
        else if (rawFraction < 0.0)
        {
            trackingStatus = "Scheduled";
        }
        else if (rawFraction >= 1.0)
        {
            trackingStatus = "Landed";
        }
        else
        {
            trackingStatus = "EnRoute";
        }

        double totalDistanceKm = Math.Round(GeoMath.HaversineDistanceKm(dep.Latitude, dep.Longitude, arr.Latitude, arr.Longitude), 1);
        var (currLat, currLon) = GeoMath.InterpolateGreatCircle(dep.Latitude, dep.Longitude, arr.Latitude, arr.Longitude, fraction);

        // When arrived, bearing points directly at arrival; otherwise calculate heading towards destination
        double bearing = fraction >= 1.0
            ? GeoMath.CalculateBearing(dep.Latitude, dep.Longitude, arr.Latitude, arr.Longitude)
            : GeoMath.CalculateBearing(currLat, currLon, arr.Latitude, arr.Longitude);

        double altitude = GeoMath.CalculateAltitude(fraction);
        double speed = GeoMath.CalculateSpeed(fraction);
        double remainingDistanceKm = Math.Round(totalDistanceKm * (1.0 - fraction), 1);

        int totalMinutes = (int)Math.Max(1, totalDuration.TotalMinutes);
        int elapsedMinutes = rawFraction < 0.0 ? 0 : (int)Math.Min(totalMinutes, Math.Floor(elapsed.TotalMinutes));
        int remainingMinutes = rawFraction < 0.0 ? totalMinutes : (rawFraction >= 1.0 ? 0 : (int)Math.Max(0, Math.Ceiling((arrTimeUtc - currentUtc).TotalMinutes)));

        var arc = GeoMath.GenerateArc(dep.Latitude, dep.Longitude, arr.Latitude, arr.Longitude, 50)
            .Select(p => new GeoPointDto(p.Latitude, p.Longitude))
            .ToList();

        return new FlightTrackingDto
        {
            FlightId = flight.Id,
            FlightNumber = flight.FlightNumber,
            AirlineName = flight.Airline?.Name ?? "SkyReserve Carrier",
            AircraftModel = flight.Aircraft?.Model ?? "Commercial Jet",
            Status = trackingStatus,

            DepartureAirportCode = dep.IataCode,
            DepartureAirportName = dep.Name,
            DepartureCity = dep.City,
            DepartureLatitude = dep.Latitude,
            DepartureLongitude = dep.Longitude,
            DepartureTimeUtc = depTimeUtc,

            ArrivalAirportCode = arr.IataCode,
            ArrivalAirportName = arr.Name,
            ArrivalCity = arr.City,
            ArrivalLatitude = arr.Latitude,
            ArrivalLongitude = arr.Longitude,
            ArrivalTimeUtc = arrTimeUtc,

            CurrentLatitude = currLat,
            CurrentLongitude = currLon,
            Bearing = bearing,
            ProgressPercentage = Math.Round(fraction * 100.0, 1),
            AltitudeMeters = altitude,
            SpeedKmh = speed,

            TotalDurationMinutes = totalMinutes,
            ElapsedMinutes = elapsedMinutes,
            RemainingMinutes = remainingMinutes,
            TotalDistanceKm = totalDistanceKm,
            RemainingDistanceKm = remainingDistanceKm,
            EtaUtc = arrTimeUtc,
            RouteCoordinates = arc
        };
    }
}
