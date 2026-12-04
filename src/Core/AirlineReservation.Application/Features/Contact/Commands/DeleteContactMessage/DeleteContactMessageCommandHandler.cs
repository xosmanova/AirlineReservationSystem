using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.DeleteContactMessage;

public class DeleteContactMessageCommandHandler : IRequestHandler<DeleteContactMessageCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteContactMessageCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(DeleteContactMessageCommand request, CancellationToken cancellationToken)
    {
        var message = await _unitOfWork.ContactMessages.GetByIdAsync(request.Id, cancellationToken)
                      ?? throw new NotFoundException($"Mesaj tapılmadı: ID {request.Id}");

        // Soft delete (IsDeleted) via the generic repository; the global query filter hides it.
        _unitOfWork.ContactMessages.Delete(message);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, "Mesaj silindi.");
    }
}
