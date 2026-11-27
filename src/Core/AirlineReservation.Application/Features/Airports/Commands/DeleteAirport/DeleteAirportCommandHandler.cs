using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Commands.DeleteAirport;

public class DeleteAirportCommandHandler : IRequestHandler<DeleteAirportCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAirportCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(DeleteAirportCommand request, CancellationToken cancellationToken)
    {
        var airport = await _unitOfWork.Airports.GetByIdAsync(request.Id, cancellationToken);
        if (airport == null || airport.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan hava limanı tapılmadı.");
        }

        // Check if airport is linked to flights as departure or arrival
        var hasFlights = await _unitOfWork.Flights.AnyAsync(
            f => (f.DepartureAirportId == request.Id || f.ArrivalAirportId == request.Id) && !f.IsDeleted,
            cancellationToken);

        if (hasFlights)
        {
            throw new ConflictException("Bu hava limanına bağlı aktiv uçuş cədvəli (qalxış və ya eniş) mövcuddur. Uçuşları olan hava limanı birbaşa silinə bilməz.");
        }

        // Soft delete
        airport.IsDeleted = true;
        airport.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Airports.Update(airport);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, "Hava limanı uğurla silindi.");
    }
}
