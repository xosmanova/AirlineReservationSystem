using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Commands.CreateReview;

public class CreateReviewCommandHandler : IRequestHandler<CreateReviewCommand, ApiResponse<ReviewDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateReviewCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<ReviewDto>> Handle(CreateReviewCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Dto);

        if (request.UserId == Guid.Empty)
        {
            throw new UnauthorizedException("Rəy bildirmək üçün sistemə daxil olmalısınız.");
        }

        bool hasEligibleBooking = await _unitOfWork.Bookings.AnyAsync(
            b => b.UserId == request.UserId && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Completed),
            cancellationToken);

        if (!hasEligibleBooking)
        {
            throw new ForbiddenException("Rəy bildirmək üçün ən azı bir təsdiqlənmiş bilet sifarişiniz olmalıdır.");
        }

        var review = new Review
        {
            PassengerName = request.Dto.PassengerName.Trim(),
            FlightNumber = !string.IsNullOrWhiteSpace(request.Dto.FlightNumber) ? request.Dto.FlightNumber.Trim().ToUpperInvariant() : null,
            Rating = Math.Clamp(request.Dto.Rating, 1, 5),
            Comment = request.Dto.Comment.Trim(),
            Status = ReviewStatus.Pending
        };

        await _unitOfWork.Reviews.AddAsync(review, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new ReviewDto
        {
            Id = review.Id,
            PassengerName = review.PassengerName,
            FlightNumber = review.FlightNumber,
            Rating = review.Rating,
            Comment = review.Comment,
            Status = review.Status.ToString(),
            CreatedAt = review.CreatedAt
        };

        return ApiResponse<ReviewDto>.SuccessResult(
            dto,
            "Rəyiniz qəbul edildi və administrator yoxlamasından sonra saytda dərc olunacaq.",
            code: ApiCodes.ReviewSubmitted);
    }
}
