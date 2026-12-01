using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Queries.GetApprovedReviews;

public class GetApprovedReviewsQueryHandler : IRequestHandler<GetApprovedReviewsQuery, ApiResponse<IReadOnlyList<ReviewDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetApprovedReviewsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<ReviewDto>>> Handle(GetApprovedReviewsQuery request, CancellationToken cancellationToken)
    {
        var reviews = await _unitOfWork.Reviews.GetApprovedReviewsAsync(request.Limit, cancellationToken);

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
