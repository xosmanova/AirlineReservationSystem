using AirlineReservation.API.Extensions;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Generators;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Application.Features.Flights.Commands.CreateFlight;
using AirlineReservation.Application.Features.Flights.Commands.BulkCreateFlights;
using AirlineReservation.Application.Features.Flights.Commands.CancelFlight;
using AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;
using AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;
using AirlineReservation.Application.Features.Flights.Queries.GetAdminFlights;
using AirlineReservation.Application.Features.Flights.Queries.GetAllFlights;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightRoutes;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightById;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightCateringReport;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightSeatMap;
using AirlineReservation.Application.Features.Flights.Queries.GetRouteStartingPrices;
using AirlineReservation.Application.Features.Flights.Queries.SearchFlights;
using AirlineReservation.Application.Features.Seats.Commands.BlockFlightSeat;
using AirlineReservation.Application.Features.Seats.Commands.CreateSeatHold;
using AirlineReservation.Application.Features.Seats.Commands.ReleaseSeatHolds;
using AirlineReservation.Application.Features.Seats.Commands.UnblockFlightSeat;
using AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatBlocks;
using AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatInventory;
using AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatStatus;
using AirlineReservation.Application.Features.Seats.Queries.GetMySeatHolds;
using AirlineReservation.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// RESTful Controller for flight search, details, and interactive seat map operations.
/// </summary>
public class FlightsController : BaseApiController
{
    /// <summary>
    /// Retrieves every flight with full details (admin only). The admin panel uses the paged
    /// GET /flights/admin; the public tracking selector uses GET /tracking/flights.
    /// </summary>
    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FlightDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        var result = await Mediator.Send(new GetAllFlightsQuery());
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Paged admin flight list, filtered and sorted in the database: upcoming flights soonest first,
    /// then past flights most recent first.
    /// </summary>
    /// <param name="search">Matches flight number, airline name, departure or arrival city.</param>
    /// <param name="origin">Departure airport IATA code.</param>
    /// <param name="destination">Arrival airport IATA code.</param>
    /// <param name="status">Flight status.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Items per page (1-100, default 10).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<FlightDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAdminList(
        [FromQuery] string? search,
        [FromQuery] string? origin,
        [FromQuery] string? destination,
        [FromQuery] FlightStatus? status,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await Mediator.Send(
            new GetAdminFlightsQuery(search, origin, destination, status, page, pageSize),
            cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves unique flight routes grouped by origin and destination with flight counts and price statistics.
    /// </summary>
    [HttpGet("routes")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FlightRouteSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoutes()
    {
        var result = await Mediator.Send(new GetFlightRoutesQuery());
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Starting prices of the cheapest upcoming flights from one airport to several destinations
    /// (e.g. ?from=GYD&amp;to=IST,DXB). Destinations without an upcoming flight are left out.
    /// </summary>
    [HttpGet("route-prices")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RouteStartingPriceDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRouteStartingPrices([FromQuery] string? from, [FromQuery] string? to)
    {
        var result = await Mediator.Send(new GetRouteStartingPricesQuery(from ?? string.Empty, to ?? string.Empty));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Creates a new flight schedule entry (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateFlightDto dto)
    {
        var command = new CreateFlightCommand(
            dto.FlightNumber,
            dto.AirlineId,
            dto.AircraftId,
            dto.DepartureAirportId,
            dto.ArrivalAirportId,
            dto.DepartureTimeUtc,
            dto.ArrivalTimeUtc,
            dto.BasePrice,
            dto.Stops);

        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Schedules multiple recurring flights across a date range and days of week without conflicts (Admin only).
    /// </summary>
    [HttpPost("bulk")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<BulkCreateFlightsResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkCreate([FromBody] BulkCreateFlightsDto dto)
    {
        var command = new BulkCreateFlightsCommand(
            dto.FlightNumber,
            dto.AirlineId,
            dto.AircraftId,
            dto.DepartureAirportId,
            dto.ArrivalAirportId,
            dto.DepartureTimeOfDay,
            dto.DurationMinutes,
            dto.StartDate,
            dto.EndDate,
            dto.DaysOfWeek,
            dto.BasePrice,
            dto.Stops);

        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates an existing flight's schedule, aircraft and base price (Admin only).
    /// The status is not changed here: use /flights/{id}/status or /flights/{id}/cancel.
    /// The aircraft cannot be changed while the flight has active tickets or seat holds (409).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateFlightDto dto)
    {
        var command = new UpdateFlightCommand(
            id,
            dto.AircraftId,
            dto.DepartureTimeUtc,
            dto.ArrivalTimeUtc,
            dto.BasePrice);

        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates the status of an existing flight (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/status")]
    [HttpPost("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateFlightStatusDto dto)
    {
        var command = new UpdateFlightStatusCommand(id, dto.Status);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Cancels a flight and refunds 100% of all associated active bookings within a transaction (Admin only).
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightCancellationResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id)
    {
        var command = new CancelFlightCommand(id);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Searches available scheduled flights by departure/arrival airports, date, and optional filters.
    /// </summary>
    /// <param name="query">Search criteria including routes, dates, passengers, price, and stops.</param>
    /// <returns>Standardized ApiResponse containing matching flights with available seat counts.</returns>
    [HttpGet]
    [HttpGet("search")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<FlightDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] SearchFlightsQuery query)
    {
        var result = await Mediator.Send(query);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves complete details of a specific flight by its unique ID.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Standardized ApiResponse containing flight details and current seat availability.</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<FlightDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await Mediator.Send(new GetFlightByIdQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves structured aircraft cabin seat map with real-time seat statuses and dynamic pricing.
    /// Supports optional user authentication to flag heldByMe seats without rejecting anonymous callers.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Standardized ApiResponse containing structured seat map rows.</returns>
    [HttpGet("{id:int}/seats")]
    [HttpGet("{id:int}/seatmap")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SeatMapDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSeatMap(int id)
    {
        var userId = TryExtractUserId();
        var result = await Mediator.Send(new GetFlightSeatMapQuery(id, userId));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves lightweight delta seat availability and hold statuses for interactive map polling.
    /// Returns only non-available (Held, Occupied, Blocked) seats and server generation timestamp.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Standardized ApiResponse containing non-available seat statuses and generation timestamp.</returns>
    [HttpGet("{id:int}/seatmap/status")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SeatStatusSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSeatMapStatus(int id)
    {
        var userId = TryExtractUserId();
        var result = await Mediator.Send(new GetFlightSeatStatusQuery(id, userId));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Renders standalone SVG aircraft cabin map for direct browser display or iframe embedding.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Raw SVG XML content with image/svg+xml MIME type.</returns>
    [HttpGet("{id:int}/seatmap/svg")]
    [Produces("image/svg+xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSeatMapSvg(int id)
    {
        var result = await Mediator.Send(new GetFlightSeatMapQuery(id));
        if (!result.Success || result.Data == null)
        {
            return NotFound(result);
        }

        string svgMap = SvgSeatMapGenerator.Generate(
            result.Data.FlightNumber,
            result.Data.AirlineName,
            result.Data.AircraftModel,
            result.Data.Rows);

        return Content(svgMap, "image/svg+xml", System.Text.Encoding.UTF8);
    }

    /// <summary>
    /// Atomically reserves 1 to 9 seats on a flight for the authenticated user for 10 minutes.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <param name="dto">Request payload containing up to 9 distinct seat IDs.</param>
    /// <returns>Standardized ApiResponse containing held seat items and server-computed remaining seconds.</returns>
    [HttpPost("{id:int}/holds")]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting(RateLimitingExtensions.SeatHoldPolicy)]
    [ProducesResponseType(typeof(ApiResponse<SeatHoldResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSeatHold(int id, [FromBody] SeatHoldRequestDto dto)
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                          ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid or missing user identity in access token.");
        }

        var command = new CreateSeatHoldCommand(id, userId, dto?.SeatIds ?? Array.Empty<int>());
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves active seat holds on a specific flight for the authenticated user, including server-computed remaining seconds.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Standardized ApiResponse containing held seats and remaining hold seconds.</returns>
    [HttpGet("{id:int}/holds/mine")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<SeatHoldResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyHolds(int id)
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                          ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid or missing user identity in access token.");
        }

        var query = new GetMySeatHoldsQuery(id, userId);
        var result = await Mediator.Send(query);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Idempotently releases all active seat holds on a specific flight for the authenticated user.
    /// Leaves holds belonging to other passengers completely untouched.
    /// </summary>
    /// <param name="id">Unique identifier of the flight.</param>
    /// <returns>Standardized ApiResponse confirming release of holds.</returns>
    [HttpDelete("{id:int}/holds")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReleaseMyHolds(int id)
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                          ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedException("Invalid or missing user identity in access token.");
        }

        var command = new ReleaseSeatHoldsCommand(id, userId);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves comprehensive operational seat inventory for a flight including passenger details and operational blocks (Admin only).
    /// </summary>
    [HttpGet("{id:int}/inventory")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightSeatInventoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFlightSeatInventory(int id)
    {
        var result = await Mediator.Send(new GetFlightSeatInventoryQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves aggregated in-flight meal catering counts, extra meal revenue, and baggage summary for a flight (Admin only).
    /// </summary>
    [HttpGet("{id:int}/catering")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<FlightCateringReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFlightCateringReport(int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetFlightCateringReportQuery(id), cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves all active operational seat blocks for the specified flight (Admin only).
    /// </summary>
    [HttpGet("{id:int}/seats/blocks")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FlightSeatBlockDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFlightSeatBlocks(int id)
    {
        var result = await Mediator.Send(new GetFlightSeatBlocksQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Blocks a specific seat on a flight from passenger booking and holds (Admin only).
    /// </summary>
    [HttpPost("{id:int}/seats/{seatId:int}/block")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BlockFlightSeat(int id, int seatId, [FromBody] BlockSeatRequestDto? dto)
    {
        var blockedBy = User.FindFirstValue(JwtRegisteredClaimNames.Email)
                        ?? User.FindFirstValue(ClaimTypes.Email)
                        ?? "Admin";
        var command = new BlockFlightSeatCommand(id, seatId, dto?.Reason, blockedBy);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Unblocks a previously blocked seat on a flight, restoring passenger availability (Admin only).
    /// </summary>
    [HttpDelete("{id:int}/seats/{seatId:int}/block")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnblockFlightSeat(int id, int seatId)
    {
        var command = new UnblockFlightSeatCommand(id, seatId);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    private Guid? TryExtractUserId()
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                          ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}
