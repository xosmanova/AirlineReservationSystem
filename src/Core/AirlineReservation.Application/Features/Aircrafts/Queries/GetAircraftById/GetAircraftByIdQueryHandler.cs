using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftById;

public class GetAircraftByIdQueryHandler : IRequestHandler<GetAircraftByIdQuery, ApiResponse<AircraftDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAircraftByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<AircraftDto>> Handle(GetAircraftByIdQuery request, CancellationToken cancellationToken)
    {
        var aircraft = await _unitOfWork.Aircrafts.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan təyyarə tapılmadı.");
        }

        var dto = new AircraftDto
        {
            Id = aircraft.Id,
            Model = aircraft.Model,
            TailNumber = aircraft.TailNumber,
            TotalSeats = aircraft.TotalSeats,
            AirlineId = aircraft.AirlineId,
            AirlineName = aircraft.Airline?.Name ?? string.Empty,
            AirlineCode = aircraft.Airline?.Code ?? string.Empty
        };

        return ApiResponse<AircraftDto>.SuccessResult(dto, "Təyyarə məlumatları uğurla gətirildi.");
    }
}
