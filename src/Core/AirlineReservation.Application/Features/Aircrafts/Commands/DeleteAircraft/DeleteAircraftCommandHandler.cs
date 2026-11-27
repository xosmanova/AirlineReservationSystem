using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.DeleteAircraft;

public class DeleteAircraftCommandHandler : IRequestHandler<DeleteAircraftCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAircraftCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(DeleteAircraftCommand request, CancellationToken cancellationToken)
    {
        var aircraft = await _unitOfWork.Aircrafts.GetByIdAsync(request.Id, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan təyyarə tapılmadı.");
        }

        var hasFlights = await _unitOfWork.Flights.AnyAsync(
            f => f.AircraftId == request.Id && !f.IsDeleted,
            cancellationToken);

        if (hasFlights)
        {
            throw new ConflictException("Bu təyyarəyə bağlı aktiv uçuş cədvəli mövcuddur. Reysləri olan təyyarə birbaşa silinə bilməz.");
        }

        // Soft delete
        aircraft.IsDeleted = true;
        aircraft.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Aircrafts.Update(aircraft);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, "Təyyarə uğurla silindi.");
    }
}
