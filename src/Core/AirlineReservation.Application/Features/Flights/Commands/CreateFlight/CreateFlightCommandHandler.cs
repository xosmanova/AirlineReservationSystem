using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.CreateFlight;

public class CreateFlightCommandHandler : IRequestHandler<CreateFlightCommand, ApiResponse<FlightDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public CreateFlightCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<FlightDto>> Handle(CreateFlightCommand request, CancellationToken cancellationToken)
    {
        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.AirlineId, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AirlineId} olan aviaşirkət tapılmadı.");
        }

        var aircraft = await _unitOfWork.Aircrafts.GetByIdAsync(request.AircraftId, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AircraftId} olan təyyarə tapılmadı.");
        }

        var depAirport = await _unitOfWork.Airports.GetByIdAsync(request.DepartureAirportId, cancellationToken);
        if (depAirport == null || depAirport.IsDeleted)
        {
            throw new NotFoundException($"ID {request.DepartureAirportId} olan qalxış hava limanı tapılmadı.");
        }

        var arrAirport = await _unitOfWork.Airports.GetByIdAsync(request.ArrivalAirportId, cancellationToken);
        if (arrAirport == null || arrAirport.IsDeleted)
        {
            throw new NotFoundException($"ID {request.ArrivalAirportId} olan eniş hava limanı tapılmadı.");
        }

        var conflict = await _unitOfWork.Flights.GetConflictingFlightAsync(
            request.AircraftId,
            request.DepartureTimeUtc,
            request.ArrivalTimeUtc,
            excludeFlightId: null,
            cancellationToken: cancellationToken);

        if (conflict != null)
        {
            throw new ConflictException(
                $"Təyyarə cədvəl toqquşması aşkarlandı: Bu təyyarə üçün artıq '{conflict.FlightNumber}' nömrəli reys planlaşdırılıb ({conflict.DepartureTimeUtc:yyyy-MM-dd HH:mm} - {conflict.ArrivalTimeUtc:yyyy-MM-dd HH:mm} UTC). Uçuşlar arasında ən azı 30 dəqiqə fasilə olmalıdır.");
        }

        var normalizedFlightNumber = request.FlightNumber.Trim().ToUpperInvariant();

        var flight = new Flight
        {
            FlightNumber = normalizedFlightNumber,
            AirlineId = request.AirlineId,
            AircraftId = request.AircraftId,
            DepartureAirportId = request.DepartureAirportId,
            ArrivalAirportId = request.ArrivalAirportId,
            DepartureTimeUtc = request.DepartureTimeUtc,
            ArrivalTimeUtc = request.ArrivalTimeUtc,
            BasePrice = request.BasePrice,
            Stops = request.Stops,
            Status = FlightStatus.Scheduled,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false,
            Airline = airline,
            Aircraft = aircraft,
            DepartureAirport = depAirport,
            ArrivalAirport = arrAirport
        };

        await _unitOfWork.Flights.AddAsync(flight, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(flight);
        dto.TotalSeats = aircraft.TotalSeats;
        dto.AircraftModel = aircraft.Model;
        dto.AvailableSeatsCount = aircraft.TotalSeats;

        return ApiResponse<FlightDto>.SuccessResult(dto, "Yeni reys uğurla yaradıldı və cədvələ əlavə edildi.", 201);
    }
}
