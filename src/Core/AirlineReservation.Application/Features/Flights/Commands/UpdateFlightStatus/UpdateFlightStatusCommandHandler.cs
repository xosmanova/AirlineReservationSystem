using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Enums;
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

        if (request.Status == FlightStatus.Cancelled && flight.Status != FlightStatus.Cancelled)
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);
            try
            {
                var nowUtc = DateTime.UtcNow;
                flight.Status = FlightStatus.Cancelled;
                flight.UpdatedAt = nowUtc;
                _unitOfWork.Flights.Update(flight);

                var activeBookings = await _unitOfWork.Bookings.GetActiveBookingsByFlightIdAsync(flight.Id, cancellationToken);
                foreach (var booking in activeBookings)
                {
                    booking.Status = BookingStatus.Cancelled;
                    booking.RefundAmount = booking.TotalAmount;
                    booking.CancelledAtUtc = nowUtc;

                    foreach (var ticket in booking.Tickets.Where(t => t.FlightId == flight.Id))
                    {
                        ticket.IsCancelled = true;
                        ticket.CancelledAtUtc = nowUtc;
                    }

                    if (booking.Payment != null)
                    {
                        booking.Payment.Status = PaymentStatus.Refunded;
                    }

                    _unitOfWork.Bookings.Update(booking);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                var dto = _mapper.ToDto(flight);
                dto.TotalSeats = flight.Aircraft?.TotalSeats ?? 0;
                dto.AircraftModel = flight.Aircraft?.Model ?? string.Empty;

                var message = activeBookings.Count > 0
                    ? $"Uçuş ləğv edildi və {activeBookings.Count} rezervasiya 100% geri qaytarıldı."
                    : "Uçuş statusu 'Cancelled' olaraq dəyişdirildi.";

                return ApiResponse<FlightDto>.SuccessResult(dto, message);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        flight.Status = request.Status;
        flight.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Flights.Update(flight);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var normalDto = _mapper.ToDto(flight);
        normalDto.TotalSeats = flight.Aircraft?.TotalSeats ?? 0;
        normalDto.AircraftModel = flight.Aircraft?.Model ?? string.Empty;

        return ApiResponse<FlightDto>.SuccessResult(normalDto, $"Uçuş statusu '{request.Status}' olaraq dəyişdirildi.");
    }
}
