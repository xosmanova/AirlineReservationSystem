using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;

public class UpdateFlightCommandHandler : IRequestHandler<UpdateFlightCommand, ApiResponse<FlightDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public UpdateFlightCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<FlightDto>> Handle(UpdateFlightCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.Id, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan uçuş tapılmadı.");
        }

        var aircraft = await _unitOfWork.Aircrafts.GetByIdAsync(request.AircraftId, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AircraftId} olan təyyarə tapılmadı.");
        }

        // A cancelled flight no longer occupies its aircraft, so its schedule cannot clash
        if (flight.Status != Domain.Enums.FlightStatus.Cancelled)
        {
            var conflict = await _unitOfWork.Flights.GetConflictingFlightAsync(
                request.AircraftId,
                request.DepartureTimeUtc,
                request.ArrivalTimeUtc,
                excludeFlightId: request.Id,
                cancellationToken: cancellationToken);

            if (conflict != null)
            {
                throw new ConflictException(
                    $"Təyyarə cədvəl toqquşması aşkarlandı: Bu təyyarə üçün artıq '{conflict.FlightNumber}' nömrəli reys planlaşdırılıb ({conflict.DepartureTimeUtc:yyyy-MM-dd HH:mm} - {conflict.ArrivalTimeUtc:yyyy-MM-dd HH:mm} UTC). Uçuşlar arasında ən azı 30 dəqiqə fasilə olmalıdır.");
            }
        }

        flight.AircraftId = request.AircraftId;
        flight.DepartureTimeUtc = request.DepartureTimeUtc;
        flight.ArrivalTimeUtc = request.ArrivalTimeUtc;
        flight.BasePrice = request.BasePrice;
        // The status is intentionally left unchanged: only /status and /cancel may change it
        flight.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Flights.Update(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(flight);
        dto.TotalSeats = aircraft.TotalSeats;
        dto.AircraftModel = aircraft.Model;

        return ApiResponse<FlightDto>.SuccessResult(dto, "Uçuş məlumatları uğurla yeniləndi.");
    }
}
