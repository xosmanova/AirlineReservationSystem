using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Generators;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.CreateAircraft;

public class CreateAircraftCommandHandler : IRequestHandler<CreateAircraftCommand, ApiResponse<AircraftDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateAircraftCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<AircraftDto>> Handle(CreateAircraftCommand request, CancellationToken cancellationToken)
    {
        var normalizedTail = request.TailNumber.Trim().ToUpperInvariant();

        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.AirlineId, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AirlineId} olan aviaşirkət tapılmadı.");
        }

        var exists = await _unitOfWork.Aircrafts.AnyAsync(
            a => a.TailNumber == normalizedTail && !a.IsDeleted,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException($"'{normalizedTail}' qeydiyyat nömrəli təyyarə artıq mövcuddur.");
        }

        var layout = "WideBody".Equals(request.LayoutType, StringComparison.OrdinalIgnoreCase)
            ? AircraftLayoutType.WideBody
            : AircraftLayoutType.NarrowBody;

        var seatDescriptors = SeatLayoutGenerator.Generate(request.TotalRows, layout, businessRows: 4);

        var aircraft = new Aircraft
        {
            Model = request.Model.Trim(),
            TailNumber = normalizedTail,
            TotalSeats = seatDescriptors.Count,
            AirlineId = request.AirlineId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _unitOfWork.Aircrafts.AddAsync(aircraft, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var seats = seatDescriptors.Select(desc => new Seat
        {
            AircraftId = aircraft.Id,
            SeatNumber = desc.SeatNumber,
            RowNumber = desc.RowNumber,
            ColumnLetter = desc.ColumnLetter,
            SeatClass = desc.SeatClass,
            BasePriceMultiplier = desc.BasePriceMultiplier,
            IsWindow = desc.IsWindow,
            IsAisle = desc.IsAisle,
            IsExitRow = desc.IsExitRow,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        }).ToList();

        await _unitOfWork.Seats.AddRangeAsync(seats, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new AircraftDto
        {
            Id = aircraft.Id,
            Model = aircraft.Model,
            TailNumber = aircraft.TailNumber,
            TotalSeats = aircraft.TotalSeats,
            AirlineId = aircraft.AirlineId,
            AirlineName = airline.Name,
            AirlineCode = airline.Code
        };

        return ApiResponse<AircraftDto>.SuccessResult(dto, "Təyyarə və oturacaq sxemi uğurla yaradıldı.", 201);
    }
}
