using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Commands.CancelFlight;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;

public class UpdateFlightStatusCommandHandler : IRequestHandler<UpdateFlightStatusCommand, ApiResponse<FlightDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;
    private readonly IFlightCancellationService _cancellationService;

    public UpdateFlightStatusCommandHandler(
        IUnitOfWork unitOfWork,
        AirlineMappingProfile mapper,
        IFlightCancellationService cancellationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _cancellationService = cancellationService ?? throw new ArgumentNullException(nameof(cancellationService));
    }

    public async Task<ApiResponse<FlightDto>> Handle(UpdateFlightStatusCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.Id, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan uçuş tapılmadı.");
        }

        if (request.Status == FlightStatus.Cancelled)
        {
            // Same path as POST /flights/{id}/cancel: bookings, tickets and gateway refunds included
            var outcome = await _cancellationService.CancelAsync(flight, cancellationToken);
            return ApiResponse<FlightDto>.SuccessResult(
                ToDto(flight),
                CancelFlightCommandHandler.BuildMessage(flight.FlightNumber, outcome));
        }

        flight.Status = request.Status;
        flight.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Flights.Update(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<FlightDto>.SuccessResult(ToDto(flight), $"Uçuş statusu '{request.Status}' olaraq dəyişdirildi.");
    }

    private FlightDto ToDto(Domain.Entities.Flight flight)
    {
        var dto = _mapper.ToDto(flight);
        dto.TotalSeats = flight.Aircraft?.TotalSeats ?? 0;
        dto.AircraftModel = flight.Aircraft?.Model ?? string.Empty;
        return dto;
    }
}
