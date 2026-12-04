using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Dashboard;
using MediatR;

namespace AirlineReservation.Application.Features.Dashboard.Queries.GetDashboardStats;

/// <summary>
/// Handles aggregated KPI calculations and trends retrieval for the administrative dashboard.
/// </summary>
public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, ApiResponse<DashboardStatsDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetDashboardStatsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<DashboardStatsDto>> Handle(
        GetDashboardStatsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var stats = await _unitOfWork.Bookings.GetDashboardStatsAsync(
            request.FromDate,
            request.ToDate,
            cancellationToken);

        return ApiResponse<DashboardStatsDto>.SuccessResult(stats, "Dashboard statistics calculated successfully.");
    }
}
