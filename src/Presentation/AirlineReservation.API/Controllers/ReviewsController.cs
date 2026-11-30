using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Application.Features.Reviews.Commands.CreateReview;
using AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;
using AirlineReservation.Application.Features.Reviews.Queries.GetAdminReviews;
using AirlineReservation.Application.Features.Reviews.Queries.GetApprovedReviews;
using AirlineReservation.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// Passenger reviews and feedback submission, public approved testimonials, and administrator moderation endpoints.
/// </summary>
[Route("api/v1/reviews")]
public class ReviewsController : BaseApiController
{
    /// <summary>
    /// Submits a new passenger review for flight or service experience (subject to administrator approval).
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewDto dto, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateReviewCommand(dto), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves approved reviews to display as testimonials on the public landing page.
    /// </summary>
    [HttpGet("approved")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ReviewDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApprovedReviews([FromQuery] int limit = 6, CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new GetApprovedReviewsQuery(limit), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves all reviews for administrator moderation, optionally filtered by status (Pending, Approved, Rejected).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ReviewDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllReviews([FromQuery] ReviewStatus? status, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAdminReviewsQuery(status), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Approves or rejects a review with optional administrator notes.
    /// </summary>
    [HttpPut("{id:int}/moderate")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ModerateReview(int id, [FromBody] ModerateReviewDto dto, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new ModerateReviewCommand(id, dto), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
