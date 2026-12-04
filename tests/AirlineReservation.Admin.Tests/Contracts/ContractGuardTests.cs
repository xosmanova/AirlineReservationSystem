using static AirlineReservation.Admin.Tests.Contracts.ContractTestKit;
using AdminFlightStatus = AirlineReservation.Admin.Models.Flights.FlightStatus;
using AdminSeatClass = AirlineReservation.Admin.Models.Aircrafts.SeatClass;
using AdminSeatStatus = AirlineReservation.Admin.Models.Seats.SeatStatus;
using DomainFlightStatus = AirlineReservation.Domain.Enums.FlightStatus;
using DomainSeatClass = AirlineReservation.Domain.Enums.SeatClass;
using DomainSeatStatus = AirlineReservation.Domain.Enums.SeatStatus;

namespace AirlineReservation.Admin.Tests.Contracts;

/// <summary>
/// Müqavilə alətinin özünü və enum adlarının uyğunluğunu yoxlayır.
/// </summary>
public class ContractGuardTests
{
    private sealed class ApiShape
    {
        public int TotalTicketsSold { get; set; }
        public List<ApiChild> Items { get; set; } = [];
    }

    private sealed class ApiChild
    {
        public string Route { get; set; } = string.Empty;
    }

    private sealed class MismatchedViewModel
    {
        public int TotalSoldTickets { get; set; }
        public List<MismatchedChild> Items { get; set; } = [];
        public string Computed => "hesablanan sahə yoxlanmır";
    }

    private sealed class MismatchedChild
    {
        public string DepartureIata { get; set; } = string.Empty;
    }

    [Fact]
    public async Task Kit_Reports_Every_Renamed_Field_With_Path()
    {
        var viewModel = await RoundTripAsync<MismatchedViewModel>(CreateSample<ApiShape>());

        var empty = FindEmptyMembers(viewModel);

        Assert.Equal(["TotalSoldTickets", "Items[0].DepartureIata"], empty);
    }

    [Fact]
    public async Task Kit_Fails_When_Types_Are_Incompatible()
    {
        // API string göndərir, ViewModel DateTime gözləyir → ApiClient uğursuz cavab qaytarır, alət testi düşürür.
        var payload = new { date = "15 mart" };

        await Assert.ThrowsAnyAsync<Exception>(() => RoundTripAsync<DateHolder>(payload));
    }

    private sealed class DateHolder
    {
        public DateTime Date { get; set; }
    }

    // API enum-ları string kimi göndərir: Admin enum-unda olmayan ad gəlsə, bütün cavab oxunmur.
    [Theory]
    [InlineData(typeof(DomainFlightStatus), typeof(AdminFlightStatus))]
    [InlineData(typeof(DomainSeatClass), typeof(AdminSeatClass))]
    [InlineData(typeof(DomainSeatStatus), typeof(AdminSeatStatus))]
    public void Admin_Enum_Knows_Every_Api_Enum_Name(Type apiEnum, Type adminEnum)
    {
        var missing = Enum.GetNames(apiEnum).Except(Enum.GetNames(adminEnum)).ToList();

        Assert.True(missing.Count == 0,
            $"{adminEnum.FullName} enum-unda API dəyərləri çatışmır: {string.Join(", ", missing)}");
    }
}
