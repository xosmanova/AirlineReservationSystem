using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Queries.GetAdminReviews;

public class GetAdminReviewsQueryHandler : IRequestHandler<GetAdminReviewsQuery, ApiResponse<IReadOnlyList<ReviewDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAdminReviewsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<ReviewDto>>> Handle(GetAdminReviewsQuery request, CancellationToken cancellationToken)
    {
        var reviews = await _unitOfWork.Reviews.GetAllReviewsAsync(request.Status, cancellationToken);

        var dtos = reviews.Select(r => new ReviewDto
        {
            Id = r.Id,
            PassengerName = r.PassengerName,
            FlightNumber = r.FlightNumber,
            Rating = r.Rating,
            Comment = r.Comment,
            Status = r.Status.ToString(),
            CreatedAt = r.CreatedAt,
            ModeratedAtUtc = r.ModeratedAtUtc,
            ModeratorNotes = r.ModeratorNotes
        }).ToList();

        return ApiResponse<IReadOnlyList<ReviewDto>>.SuccessResult(dtos);
    }
}
