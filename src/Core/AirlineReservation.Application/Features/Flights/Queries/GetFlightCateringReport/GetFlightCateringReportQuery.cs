using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetFlightCateringReport;

/// <summary>
/// Query to retrieve the catering and baggage loading manifest for a scheduled flight.
/// </summary>
public sealed record GetFlightCateringReportQuery(int FlightId) : IRequest<ApiResponse<FlightCateringReportDto>>;
