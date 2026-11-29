using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Dashboard;
using MediatR;

namespace AirlineReservation.Application.Features.Dashboard.Queries.GetDashboardStats;

/// <summary>
/// Query to calculate and aggregate system-wide KPIs and visualization metrics for the admin dashboard.
/// </summary>
public record GetDashboardStatsQuery(
    DateTime? FromDate = null,
    DateTime? ToDate = null) : IRequest<ApiResponse<DashboardStatsDto>>;
