using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;

public class ModerateReviewCommandHandler : IRequestHandler<ModerateReviewCommand, ApiResponse<ReviewDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ModerateReviewCommandHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<ReviewDto>> Handle(ModerateReviewCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Dto);

        var review = await _unitOfWork.Reviews.GetByIdAsync(request.Id, cancellationToken);
        if (review == null)
        {
            throw new NotFoundException($"Rəy tapılmadı: ID {request.Id}");
        }

        review.Status = request.Dto.Status;
        review.ModeratorNotes = request.Dto.ModeratorNotes?.Trim();
        review.ModeratedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

        _unitOfWork.Reviews.Update(review);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new ReviewDto
        {
            Id = review.Id,
            PassengerName = review.PassengerName,
            FlightNumber = review.FlightNumber,
            Rating = review.Rating,
            Comment = review.Comment,
            Status = review.Status.ToString(),
            CreatedAt = review.CreatedAt,
            ModeratedAtUtc = review.ModeratedAtUtc,
            ModeratorNotes = review.ModeratorNotes
        };

        string statusText = review.Status == Domain.Enums.ReviewStatus.Approved ? "təsdiqləndi" : "rədd edildi";
        return ApiResponse<ReviewDto>.SuccessResult(dto, $"Rəy uğurla {statusText}.");
    }
}
