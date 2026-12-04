using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Queries.GetApprovedReviews;

public class GetApprovedReviewsQueryHandler : IRequestHandler<GetApprovedReviewsQuery, ApiResponse<IReadOnlyList<ReviewDto>>>
{
    public const int MinLimit = 1;
    public const int MaxLimit = 50;

    private readonly IUnitOfWork _unitOfWork;

    public GetApprovedReviewsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<ReviewDto>>> Handle(GetApprovedReviewsQuery request, CancellationToken cancellationToken)
    {
        // Public endpoint: clamp instead of rejecting, so ?limit=100000 cannot dump every review
        // and a negative value cannot reach SQL (TOP with a negative count is a 500)
        var limit = Math.Clamp(request.Limit, MinLimit, MaxLimit);
        var reviews = await _unitOfWork.Reviews.GetApprovedReviewsAsync(limit, cancellationToken);

        var dtos = reviews.Select(r => new ReviewDto
        {
            Id = r.Id,
            PassengerName = r.PassengerName,
            FlightNumber = r.FlightNumber,
            Rating = r.Rating,
            Comment = r.Comment,
            Status = r.Status.ToString(),
            CreatedAt = r.CreatedAt
        }).ToList();

        return ApiResponse<IReadOnlyList<ReviewDto>>.SuccessResult(dtos);
    }
}
