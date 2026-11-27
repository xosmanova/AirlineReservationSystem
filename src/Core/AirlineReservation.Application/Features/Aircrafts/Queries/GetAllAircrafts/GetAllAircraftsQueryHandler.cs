using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Queries.GetAllAircrafts;

public class GetAllAircraftsQueryHandler : IRequestHandler<GetAllAircraftsQuery, ApiResponse<IReadOnlyList<AircraftDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllAircraftsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<AircraftDto>>> Handle(GetAllAircraftsQuery request, CancellationToken cancellationToken)
    {
        var aircrafts = await _unitOfWork.Aircrafts.GetAllWithAirlineAsync(cancellationToken);

        var dtos = aircrafts.Select(a => new AircraftDto
        {
            Id = a.Id,
            Model = a.Model,
            TailNumber = a.TailNumber,
            TotalSeats = a.TotalSeats,
            AirlineId = a.AirlineId,
            AirlineName = a.Airline?.Name ?? string.Empty,
            AirlineCode = a.Airline?.Code ?? string.Empty
        }).ToList();

        return ApiResponse<IReadOnlyList<AircraftDto>>.SuccessResult(dtos, $"Found {dtos.Count} aircraft(s).");
    }
}
