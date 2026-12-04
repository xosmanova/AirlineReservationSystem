using AirlineReservation.API.Extensions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Application.Features.Contact.Commands.CreateContactMessage;
using AirlineReservation.Application.Features.Contact.Commands.DeleteContactMessage;
using AirlineReservation.Application.Features.Contact.Commands.MarkContactMessageRead;
using AirlineReservation.Application.Features.Contact.Queries.GetContactMessageById;
using AirlineReservation.Application.Features.Contact.Queries.GetContactMessages;
using AirlineReservation.Application.Features.Contact.Queries.GetUnreadContactCount;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// Public contact form submissions and the administrator inbox.
/// </summary>
[Route("api/v1/contact")]
public class ContactController : BaseApiController
{
    /// <summary>
    /// Submits a message from the public contact form (anonymous, rate-limited per IP).
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.ContactPolicy)]
    [ProducesResponseType(typeof(ApiResponse<ContactMessageReceiptDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create([FromBody] CreateContactMessageDto dto, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateContactMessageCommand(dto), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Lists contact messages, newest first, optionally only unread ones.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ContactMessageDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new GetContactMessagesQuery(unreadOnly, page, pageSize), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Number of unread messages (admin sidebar badge).
    /// </summary>
    [HttpGet("unread-count")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ContactUnreadCountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetUnreadContactCountQuery(), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves a single contact message. Does not change its read state.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ContactMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetContactMessageByIdQuery(id), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Marks a message as read (idempotent).
    /// </summary>
    [HttpPut("{id:int}/read")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ContactMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new MarkContactMessageReadCommand(id), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Deletes a message (soft delete).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeleteContactMessageCommand(id), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
