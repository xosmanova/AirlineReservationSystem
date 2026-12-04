using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetAdminFlights;

/// <summary>Paged, filtered flight list for the admin panel (filtering and sorting happen in the database).</summary>
public sealed record GetAdminFlightsQuery(
    string? Search = null,
    string? Origin = null,
    string? Destination = null,
    FlightStatus? Status = null,
    int Page = 1,
    int PageSize = 10) : IRequest<ApiResponse<PagedResult<FlightDto>>>;
