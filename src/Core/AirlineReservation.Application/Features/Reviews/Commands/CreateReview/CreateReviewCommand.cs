using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Commands.CreateReview;

public record CreateReviewCommand(Guid UserId, CreateReviewDto Dto) : IRequest<ApiResponse<ReviewDto>>;
