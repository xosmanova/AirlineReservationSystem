using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Commands.CreateReview;

public record CreateReviewCommand(CreateReviewDto Dto) : IRequest<ApiResponse<ReviewDto>>;
