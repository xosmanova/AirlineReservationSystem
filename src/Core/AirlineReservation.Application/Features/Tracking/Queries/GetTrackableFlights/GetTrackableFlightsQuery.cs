using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Tracking;
using MediatR;

namespace AirlineReservation.Application.Features.Tracking.Queries.GetTrackableFlights;

/// <summary>
/// Flights that can be tracked right now (public). <paramref name="IncludeFlightId"/> keeps a flight opened
/// by link (?flightId=) in the list even outside the time window.
/// </summary>
public sealed record GetTrackableFlightsQuery(int? IncludeFlightId = null) : IRequest<ApiResponse<IReadOnlyList<TrackableFlightDto>>>;
