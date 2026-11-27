using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;

public class UpdateFlightStatusCommandHandler : IRequestHandler<UpdateFlightStatusCommand, ApiResponse<FlightDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public UpdateFlightStatusCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<FlightDto>> Handle(UpdateFlightStatusCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.Id, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan uçuş tapılmadı.");
        }

        flight.Status = request.Status;
        flight.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Flights.Update(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(flight);
        dto.TotalSeats = flight.Aircraft?.TotalSeats ?? 0;
        dto.AircraftModel = flight.Aircraft?.Model ?? string.Empty;

        return ApiResponse<FlightDto>.SuccessResult(dto, $"Uçuş statusu '{request.Status}' olaraq dəyişdirildi.");
    }
}
