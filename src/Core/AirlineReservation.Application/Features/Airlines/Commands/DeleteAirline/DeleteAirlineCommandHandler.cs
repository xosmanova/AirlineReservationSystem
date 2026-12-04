using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.DeleteAirline;

public class DeleteAirlineCommandHandler : IRequestHandler<DeleteAirlineCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAirlineCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(DeleteAirlineCommand request, CancellationToken cancellationToken)
    {
        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.Id, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan aviaşirkət tapılmadı.");
        }

        // Rule: Do not delete if airline is associated with flights or aircraft
        var hasFlights = await _unitOfWork.Flights.AnyAsync(
            f => f.AirlineId == request.Id && !f.IsDeleted,
            cancellationToken);

        if (hasFlights)
        {
            throw new ConflictException("Bu aviaşirkətə bağlı uçuş cədvəli mövcuddur. Uçuşları olan aviaşirkət birbaşa silinə bilməz.");
        }

        var hasAircraft = await _unitOfWork.Repository<Aircraft>().AnyAsync(
            a => a.AirlineId == request.Id && !a.IsDeleted,
            cancellationToken);

        if (hasAircraft)
        {
            throw new ConflictException("Bu aviaşirkətə bağlı təyyarələr mövcuddur. Əvvəlcə təyyarələri başqa aviaşirkətə keçirin və ya silin.");
        }

        // Soft delete
        airline.IsDeleted = true;
        airline.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Airlines.Update(airline);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, "Aviaşirkət uğurla silindi.");
    }
}
