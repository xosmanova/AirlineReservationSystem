using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using MediatR;

namespace AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;

public record ModerateReviewCommand(int Id, ModerateReviewDto Dto) : IRequest<ApiResponse<ReviewDto>>;
