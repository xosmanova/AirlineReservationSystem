namespace AirlineReservation.Application.Common.Helpers;

/// <summary>
/// Spherical trigonometry and geospatial utilities for flight navigation and trajectory tracking.
/// Based on Great Circle (orthodromic) navigation formulas on a spherical Earth (WGS-84 mean radius 6371 km).
/// </summary>
public static class GeoMath
{
    public const double EarthRadiusKm = 6371.0;
    private const double DegToRad = Math.PI / 180.0;
    private const double RadToDeg = 180.0 / Math.PI;

    /// <summary>
    /// Calculates the great-circle distance between two decimal degree coordinates using the Haversine formula.
    /// </summary>
    public static double HaversineDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        double phi1 = lat1 * DegToRad;
        double phi2 = lat2 * DegToRad;
        double deltaPhi = (lat2 - lat1) * DegToRad;
        double deltaLambda = (lon2 - lon1) * DegToRad;

        double a = Math.Sin(deltaPhi / 2.0) * Math.Sin(deltaPhi / 2.0) +
                   Math.Cos(phi1) * Math.Cos(phi2) *
                   Math.Sin(deltaLambda / 2.0) * Math.Sin(deltaLambda / 2.0);

        a = Math.Clamp(a, 0.0, 1.0);
        double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        return EarthRadiusKm * c;
    }

    /// <summary>
    /// Calculates initial bearing (azimuth / heading in degrees 0° to 360°) from point 1 to point 2.
    /// </summary>
    public static double CalculateBearing(double lat1, double lon1, double lat2, double lon2)
    {
        double phi1 = lat1 * DegToRad;
        double phi2 = lat2 * DegToRad;
        double deltaLambda = (lon2 - lon1) * DegToRad;

        double y = Math.Sin(deltaLambda) * Math.Cos(phi2);
        double x = Math.Cos(phi1) * Math.Sin(phi2) -
                   Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(deltaLambda);

        double theta = Math.Atan2(y, x);
        double bearing = (theta * RadToDeg + 360.0) % 360.0;
        return Math.Round(bearing, 1);
    }

    /// <summary>
    /// Interpolates an intermediate point along the great circle arc between point 1 and point 2
    /// at fraction f (0.0 = origin, 1.0 = destination).
    /// </summary>
    public static (double Latitude, double Longitude) InterpolateGreatCircle(
        double lat1, double lon1,
        double lat2, double lon2,
        double fraction)
    {
        double f = Math.Clamp(fraction, 0.0, 1.0);

        if (f <= 0.0) return (Math.Round(lat1, 5), Math.Round(lon1, 5));
        if (f >= 1.0) return (Math.Round(lat2, 5), Math.Round(lon2, 5));

        double phi1 = lat1 * DegToRad;
        double lambda1 = lon1 * DegToRad;
        double phi2 = lat2 * DegToRad;
        double lambda2 = lon2 * DegToRad;

        // Angular distance
        double distanceKm = HaversineDistanceKm(lat1, lon1, lat2, lon2);
        double delta = distanceKm / EarthRadiusKm;

        if (delta < 1e-7)
        {
            return (Math.Round(lat1, 5), Math.Round(lon1, 5));
        }

        double sinDelta = Math.Sin(delta);
        double a = Math.Sin((1.0 - f) * delta) / sinDelta;
        double b = Math.Sin(f * delta) / sinDelta;

        double x = a * Math.Cos(phi1) * Math.Cos(lambda1) + b * Math.Cos(phi2) * Math.Cos(lambda2);
        double y = a * Math.Cos(phi1) * Math.Sin(lambda1) + b * Math.Cos(phi2) * Math.Sin(lambda2);
        double z = a * Math.Sin(phi1) + b * Math.Sin(phi2);

        double phiIntermediate = Math.Atan2(z, Math.Sqrt(x * x + y * y));
        double lambdaIntermediate = Math.Atan2(y, x);

        double resultLat = phiIntermediate * RadToDeg;
        double resultLon = lambdaIntermediate * RadToDeg;

        // Normalize longitude between -180 and +180
        resultLon = (resultLon + 540.0) % 360.0 - 180.0;

        return (Math.Round(resultLat, 5), Math.Round(resultLon, 5));
    }

    /// <summary>
    /// Generates a smooth great-circle arc polyline consisting of N intermediate waypoints.
    /// </summary>
    public static List<(double Latitude, double Longitude)> GenerateArc(
        double lat1, double lon1,
        double lat2, double lon2,
        int waypoints = 50)
    {
        var points = new List<(double Latitude, double Longitude)>(waypoints + 1);
        int steps = Math.Max(2, waypoints);

        for (int i = 0; i <= steps; i++)
        {
            double f = (double)i / steps;
            points.Add(InterpolateGreatCircle(lat1, lon1, lat2, lon2, f));
        }

        return points;
    }

    /// <summary>
    /// Calculates aircraft altitude in meters based on flight progress fraction:
    /// - Climb from 0 to 15% progress: 0 to 10,500m
    /// - Cruise between 15% and 85%: ~10,500m
    /// - Descent between 85% and 100%: 10,500m to 0m
    /// </summary>
    public static double CalculateAltitude(double fraction, double cruiseAltitudeMeters = 10500.0)
    {
        if (fraction <= 0.0 || fraction >= 1.0) return 0.0;

        if (fraction < 0.15)
        {
            // Climb curve (sinusoidal)
            double t = fraction / 0.15;
            return Math.Round(cruiseAltitudeMeters * Math.Sin(t * (Math.PI / 2.0)), 0);
        }

        if (fraction > 0.85)
        {
            // Descent curve (cosine)
            double t = (fraction - 0.85) / 0.15;
            return Math.Round(cruiseAltitudeMeters * Math.Cos(t * (Math.PI / 2.0)), 0);
        }

        // Cruise
        return Math.Round(cruiseAltitudeMeters, 0);
    }

    /// <summary>
    /// Calculates ground speed in km/h based on progress fraction:
    /// - On ground (fraction &lt;= 0 or fraction &gt;= 1): 0 km/h
    /// - Climb (0 to 0.10): ramps 250 to 860 km/h
    /// - Cruise (0.10 to 0.90): ~860 km/h
    /// - Descent (0.90 to 1.0): ramps down from 860 to 250 km/h
    /// </summary>
    public static double CalculateSpeed(double fraction, double cruiseSpeedKmh = 860.0)
    {
        if (fraction <= 0.0 || fraction >= 1.0) return 0.0;

        if (fraction < 0.10)
        {
            double t = fraction / 0.10;
            return Math.Round(250.0 + (cruiseSpeedKmh - 250.0) * t, 0);
        }

        if (fraction > 0.90)
        {
            double t = (fraction - 0.90) / 0.10;
            return Math.Round(cruiseSpeedKmh - (cruiseSpeedKmh - 250.0) * t, 0);
        }

        return Math.Round(cruiseSpeedKmh, 0);
    }
}
