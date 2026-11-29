using AirlineReservation.Application.Common.Helpers;
using Xunit;

namespace AirlineReservation.Application.Tests.Common;

public class GeoMathTests
{
    // Baku Heydar Aliyev Airport (GYD)
    private const double BakuLat = 40.4675;
    private const double BakuLon = 50.0467;

    // Istanbul Airport (IST)
    private const double IstanbulLat = 41.2753;
    private const double IstanbulLon = 28.7519;

    [Fact]
    public void HaversineDistanceKm_SamePoint_ReturnsZero()
    {
        double distance = GeoMath.HaversineDistanceKm(BakuLat, BakuLon, BakuLat, BakuLon);
        Assert.Equal(0.0, distance, precision: 2);
    }

    [Fact]
    public void HaversineDistanceKm_BakuToIstanbul_ReturnsExpectedRange()
    {
        // Real-world orthodromic distance between GYD and IST is approximately 1788 km
        double distance = GeoMath.HaversineDistanceKm(BakuLat, BakuLon, IstanbulLat, IstanbulLon);

        Assert.InRange(distance, 1750.0, 1820.0);
    }

    [Fact]
    public void CalculateBearing_BakuToIstanbul_ReturnsWestwardHeading()
    {
        // Heading from Baku (East) to Istanbul (West) should be roughly west-northwest (~275° to 290°)
        double bearing = GeoMath.CalculateBearing(BakuLat, BakuLon, IstanbulLat, IstanbulLon);

        Assert.InRange(bearing, 270.0, 295.0);
    }

    [Fact]
    public void InterpolateGreatCircle_AtZero_ReturnsOriginPoint()
    {
        var (lat, lon) = GeoMath.InterpolateGreatCircle(BakuLat, BakuLon, IstanbulLat, IstanbulLon, 0.0);

        Assert.Equal(BakuLat, lat, precision: 3);
        Assert.Equal(BakuLon, lon, precision: 3);
    }

    [Fact]
    public void InterpolateGreatCircle_AtOne_ReturnsDestinationPoint()
    {
        var (lat, lon) = GeoMath.InterpolateGreatCircle(BakuLat, BakuLon, IstanbulLat, IstanbulLon, 1.0);

        Assert.Equal(IstanbulLat, lat, precision: 3);
        Assert.Equal(IstanbulLon, lon, precision: 3);
    }

    [Fact]
    public void InterpolateGreatCircle_AtHalf_ReturnsValidMidpoint()
    {
        var (lat, lon) = GeoMath.InterpolateGreatCircle(BakuLat, BakuLon, IstanbulLat, IstanbulLon, 0.5);

        // Midpoint longitude should be approximately halfway between 50.0° and 28.7° (~39.4°)
        Assert.InRange(lat, 40.0, 43.0);
        Assert.InRange(lon, 38.0, 41.0);
    }

    [Fact]
    public void GenerateArc_ReturnsRequestedNumberOfWaypoints()
    {
        var arc = GeoMath.GenerateArc(BakuLat, BakuLon, IstanbulLat, IstanbulLon, waypoints: 20);

        Assert.Equal(21, arc.Count); // 20 segments -> 21 points
        Assert.Equal(BakuLat, arc.First().Latitude, precision: 3);
        Assert.Equal(IstanbulLat, arc.Last().Latitude, precision: 3);
    }

    [Theory]
    [InlineData(0.0)]      // Pre-departure: on ground
    [InlineData(0.05)]     // Climb phase
    [InlineData(0.50)]     // Cruise phase
    [InlineData(0.95)]     // Descent phase
    [InlineData(1.0)]      // Landed: on ground
    public void CalculateAltitude_ReturnsRealisticFlightProfile(double fraction)
    {
        double altitude = GeoMath.CalculateAltitude(fraction);

        if (fraction <= 0.0 || fraction >= 1.0)
        {
            Assert.Equal(0.0, altitude);
        }
        else if (fraction == 0.50)
        {
            Assert.Equal(10500.0, altitude);
        }
        else
        {
            Assert.InRange(altitude, 1000.0, 10500.0);
        }
    }

    [Theory]
    [InlineData(0.0)]      // On ground
    [InlineData(0.05)]     // Takeoff / climb
    [InlineData(0.50)]     // Cruise
    [InlineData(0.95)]     // Approach / descent
    [InlineData(1.0)]      // Landed
    public void CalculateSpeed_ReturnsRealisticProfile(double fraction)
    {
        double speed = GeoMath.CalculateSpeed(fraction);

        if (fraction <= 0.0 || fraction >= 1.0)
        {
            Assert.Equal(0.0, speed);
        }
        else if (fraction == 0.50)
        {
            Assert.Equal(860.0, speed);
        }
        else
        {
            Assert.InRange(speed, 250.0, 860.0);
        }
    }
}
