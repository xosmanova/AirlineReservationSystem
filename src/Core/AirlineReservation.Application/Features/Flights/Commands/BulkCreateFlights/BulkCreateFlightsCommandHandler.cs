using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.BulkCreateFlights;

public class BulkCreateFlightsCommandHandler : IRequestHandler<BulkCreateFlightsCommand, ApiResponse<BulkCreateFlightsResultDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public BulkCreateFlightsCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<BulkCreateFlightsResultDto>> Handle(BulkCreateFlightsCommand request, CancellationToken cancellationToken)
    {
        if (request.DepartureAirportId == request.ArrivalAirportId)
        {
            throw new BadRequestException("Qalxış və eniş hava limanları eyni ola bilməz.");
        }

        if (request.StartDate > request.EndDate)
        {
            throw new BadRequestException("Başlanğıc tarixi bitmə tarixindən sonra ola bilməz.");
        }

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

        var candidateFlights = new List<Flight>();
        var skippedReasons = new List<string>();
        int totalRequestedDates = 0;
        var buffer = TimeSpan.FromMinutes(30);

        var normalizedFlightNumber = request.FlightNumber.Trim().ToUpperInvariant();
        var selectedDays = request.DaysOfWeek.Count > 0 ? request.DaysOfWeek.ToHashSet() : null;

        for (var date = request.StartDate; date <= request.EndDate; date = date.AddDays(1))
        {
            if (selectedDays != null && !selectedDays.Contains(date.DayOfWeek))
            {
                continue;
            }

            totalRequestedDates++;

            var depUtc = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.FromTimeSpan(request.DepartureTimeOfDay)), DateTimeKind.Utc);
            var arrUtc = depUtc.AddMinutes(request.DurationMinutes);

            // Check against existing flights in database
            var dbConflict = await _unitOfWork.Flights.GetConflictingFlightAsync(
                request.AircraftId,
                depUtc,
                arrUtc,
                excludeFlightId: null,
                turnaroundBuffer: buffer,
                cancellationToken: cancellationToken);

            if (dbConflict != null)
            {
                skippedReasons.Add($"Tarix {date:yyyy-MM-dd}: '{dbConflict.FlightNumber}' reysi ilə toqquşma aşkarlandı ({dbConflict.DepartureTimeUtc:HH:mm} - {dbConflict.ArrivalTimeUtc:HH:mm} UTC).");
                continue;
            }

            // Check against candidate flights already prepared in this batch
            var inBatchConflict = candidateFlights.FirstOrDefault(f =>
                f.DepartureTimeUtc < arrUtc.Add(buffer) && f.ArrivalTimeUtc.Add(buffer) > depUtc);

            if (inBatchConflict != null)
            {
                skippedReasons.Add($"Tarix {date:yyyy-MM-dd}: Cari partiyadakı reyslə toqquşma aşkarlandı.");
                continue;
            }

            var flight = new Flight
            {
                FlightNumber = normalizedFlightNumber,
                AirlineId = request.AirlineId,
                AircraftId = request.AircraftId,
                DepartureAirportId = request.DepartureAirportId,
                ArrivalAirportId = request.ArrivalAirportId,
                DepartureTimeUtc = depUtc,
                ArrivalTimeUtc = arrUtc,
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

            candidateFlights.Add(flight);
        }

        if (candidateFlights.Count > 0)
        {
            await _unitOfWork.Flights.AddRangeAsync(candidateFlights, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var dtoList = candidateFlights.Select(f =>
        {
            var dto = _mapper.ToDto(f);
            dto.TotalSeats = aircraft.TotalSeats;
            dto.AircraftModel = aircraft.Model;
            dto.AvailableSeatsCount = aircraft.TotalSeats;
            return dto;
        }).ToList();

        var resultDto = new BulkCreateFlightsResultDto(
            totalRequestedDates,
            candidateFlights.Count,
            skippedReasons.Count,
            skippedReasons,
            dtoList
        );

        var message = candidateFlights.Count > 0
            ? $"Cədvələ {candidateFlights.Count} yeni reys toqquşmasız əlavə edildi." + (skippedReasons.Count > 0 ? $" ({skippedReasons.Count} tarix toqquşma səbəbilə atlandı)." : string.Empty)
            : $"Heç bir reys yaradılmadı. Seçilmiş bütün {totalRequestedDates} tarixdə cədvəl toqquşması aşkarlandı.";

        return ApiResponse<BulkCreateFlightsResultDto>.SuccessResult(resultDto, message, candidateFlights.Count > 0 ? 201 : 200);
    }
}
