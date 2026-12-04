using AirlineReservation.Admin.Models.Aircrafts;
using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;
using AirlineReservation.Admin.Models.Bookings;
using AirlineReservation.Admin.Models.Contact;
using AirlineReservation.Admin.Models.Dashboard;
using AirlineReservation.Admin.Models.Flights;
using AirlineReservation.Admin.Models.Reviews;
using AirlineReservation.Admin.Models.Routes;
using AirlineReservation.Admin.Models.Seats;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using AirlineReservation.Application.DTOs.Airline;
using AirlineReservation.Application.DTOs.Airport;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Application.DTOs.Seat;
using ApiAuthResponseDto = AirlineReservation.Application.DTOs.Auth.AuthResponseDto;
using AdminAuthResponseDto = AirlineReservation.Admin.Models.Auth.AuthResponseDto;
using static AirlineReservation.Admin.Tests.Contracts.ContractTestKit;

namespace AirlineReservation.Admin.Tests.Contracts;

/// <summary>
/// Hər Admin ViewModel-in API-nin real DTO-su ilə uyğunluğunu yoxlayır:
/// DTO-nun bütün sahələri dolu olanda ViewModel-də heç bir sahə boş/0 qalmamalıdır.
/// Sahə adı API-də dəyişəndə (və ya ViewModel səhv adlandırılanda) bu testlər düşür.
/// </summary>
public class ApiViewModelContractTests
{
    private static async Task AssertContract<TDto, TViewModel>(params string[] ignoredPaths)
    {
        var viewModel = await RoundTripAsync<TViewModel>(CreateSample<TDto>()!);
        AssertFullyPopulated(viewModel, ignoredPaths);
    }

    [Fact]
    public Task Dashboard_Stats() => AssertContract<DashboardStatsDto, DashboardViewModel>(
        // Filtr dəyərləri API-dən gəlmir, controller özü doldurur.
        nameof(DashboardViewModel.FromDate), nameof(DashboardViewModel.ToDate));

    [Fact]
    public Task Flights_Item() => AssertContract<FlightDto, FlightItemViewModel>();

    [Fact]
    public Task Flights_List() => AssertContract<IReadOnlyList<FlightDto>, List<FlightItemViewModel>>();

    [Fact]
    public Task Flights_AdminPagedList() => AssertContract<PagedResult<FlightDto>, PagedFlightsViewModel>();

    [Fact]
    public Task Flights_BulkCreateResult() => AssertContract<BulkCreateFlightsResultDto, BulkCreateFlightsResultViewModel>();

    [Fact]
    public Task Flights_CancellationResult() => AssertContract<FlightCancellationResultDto, FlightCancellationResultViewModel>();

    [Fact]
    public Task Bookings_PagedList() => AssertContract<PagedResult<AdminBookingDto>, PagedBookingsViewModel>();

    [Fact]
    public Task Bookings_Details() => AssertContract<BookingDetailsDto, BookingDetailsViewModel>(
        // Ayrıca /cancel-preview sorğusu ilə controller doldurur (Bookings_CancelPreview testi).
        nameof(BookingDetailsViewModel.CancelPreview));

    [Fact]
    public Task Bookings_CancelPreview() => AssertContract<CancelBookingPreviewDto, CancelBookingPreviewViewModel>();

    [Fact]
    public Task Reviews_Item() => AssertContract<ReviewDto, ReviewAdminViewModel>();

    [Fact]
    public Task Airlines_Item() => AssertContract<AirlineDto, AirlineItemViewModel>();

    [Fact]
    public Task Airports_Item() => AssertContract<AirportDto, AirportItemViewModel>();

    [Fact]
    public Task Aircrafts_Item() => AssertContract<AircraftDto, AircraftItemViewModel>();

    [Fact]
    public Task Aircrafts_SeatTemplate() => AssertContract<AircraftSeatTemplateDto, AircraftSeatTemplateViewModel>();

    [Fact]
    public Task Routes_Summary() => AssertContract<FlightRouteSummaryDto, RouteItemViewModel>();

    [Fact]
    public Task SeatInventory_Flight() => AssertContract<FlightSeatInventoryDto, FlightSeatInventoryViewModel>(
        // Ayrıca /catering sorğusu ilə controller doldurur (SeatInventory_Catering testi).
        nameof(FlightSeatInventoryViewModel.CateringReport),
        nameof(FlightSeatInventoryViewModel.CateringLoadFailed));

    [Fact]
    public Task SeatInventory_Catering() => AssertContract<FlightCateringReportDto, FlightCateringReportViewModel>();

    [Fact]
    public Task Contact_Item() => AssertContract<ContactMessageDto, ContactMessageItemViewModel>();

    [Fact]
    public Task Contact_PagedList() => AssertContract<PagedResult<ContactMessageDto>, PagedContactMessagesViewModel>();

    [Fact]
    public Task Contact_UnreadCount() => AssertContract<ContactUnreadCountDto, ContactUnreadCountViewModel>();

    [Fact]
    public Task Auth_Login() => AssertContract<ApiAuthResponseDto, AdminAuthResponseDto>();
}
