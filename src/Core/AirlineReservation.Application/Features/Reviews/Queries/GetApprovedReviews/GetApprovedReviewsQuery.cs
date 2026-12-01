using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Queries.GetApprovedReviews;

public record GetApprovedReviewsQuery(int Limit = 6) : IRequest<ApiResponse<IReadOnlyList<ReviewDto>>>;
