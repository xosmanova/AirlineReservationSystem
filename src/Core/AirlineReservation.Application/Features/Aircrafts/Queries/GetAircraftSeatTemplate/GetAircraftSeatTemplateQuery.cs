using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftSeatTemplate;

public sealed record GetAircraftSeatTemplateQuery(int AircraftId) : IRequest<ApiResponse<AircraftSeatTemplateDto>>;

public class GetAircraftSeatTemplateQueryHandler : IRequestHandler<GetAircraftSeatTemplateQuery, ApiResponse<AircraftSeatTemplateDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAircraftSeatTemplateQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<AircraftSeatTemplateDto>> Handle(GetAircraftSeatTemplateQuery request, CancellationToken cancellationToken)
    {
        var aircraft = await _unitOfWork.Aircrafts.GetByIdWithDetailsAsync(request.AircraftId, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AircraftId} olan təyyarə tapılmadı.");
        }

        var seats = aircraft.Seats
            .OrderBy(s => s.RowNumber)
            .ThenBy(s => s.ColumnLetter)
            .Select(s => new SeatTemplateItemDto
            {
                Id = s.Id,
                AircraftId = s.AircraftId,
                SeatNumber = s.SeatNumber,
                RowNumber = s.RowNumber,
                ColumnLetter = s.ColumnLetter,
                SeatClass = s.SeatClass,
                BasePriceMultiplier = s.BasePriceMultiplier,
                IsWindow = s.IsWindow,
                IsAisle = s.IsAisle,
                IsExitRow = s.IsExitRow
            })
            .ToList();

        var dto = new AircraftSeatTemplateDto
        {
            AircraftId = aircraft.Id,
            Model = aircraft.Model,
            TailNumber = aircraft.TailNumber,
            AirlineName = aircraft.Airline?.Name ?? string.Empty,
            AirlineCode = aircraft.Airline?.Code ?? string.Empty,
            TotalSeats = aircraft.TotalSeats,
            Seats = seats
        };

        return ApiResponse<AircraftSeatTemplateDto>.SuccessResult(dto, "Təyyarə sxemi və oturacaq şablonu uğurla əldə edildi.");
    }
}
