using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Queries.GetAdminReviews;

public record GetAdminReviewsQuery(ReviewStatus? Status = null) : IRequest<ApiResponse<IReadOnlyList<ReviewDto>>>;
