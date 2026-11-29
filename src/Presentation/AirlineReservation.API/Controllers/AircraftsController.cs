using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Aircraft;
using AirlineReservation.Application.Features.Aircrafts.Commands.CreateAircraft;
using AirlineReservation.Application.Features.Aircrafts.Commands.DeleteAircraft;
using AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraft;
using AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftRowSeats;
using AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftSeatTemplate;
using AirlineReservation.Application.Features.Aircrafts.Queries.GetAllAircrafts;
using AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftById;
using AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftSeatTemplate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// RESTful Controller for aircraft fleet management and seat inventory generation.
/// </summary>
public class AircraftsController : BaseApiController
{
    /// <summary>
    /// Retrieves all aircraft in the fleet with carrier details.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AircraftDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await Mediator.Send(new GetAllAircraftsQuery());
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves a single aircraft by its unique identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AircraftDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await Mediator.Send(new GetAircraftByIdQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Registers a new aircraft in the fleet and automatically generates cabin seats (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AircraftDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateAircraftDto dto)
    {
        var command = new CreateAircraftCommand(dto.Model, dto.TailNumber, dto.AirlineId, dto.TotalRows, dto.LayoutType);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates aircraft metadata (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AircraftDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAircraftDto dto)
    {
        var command = new UpdateAircraftCommand(id, dto.Model, dto.TailNumber, dto.AirlineId);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Deletes or deactivates an aircraft if not referenced in scheduled flights (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var command = new DeleteAircraftCommand(id);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves the cabin seat template for the specified aircraft.
    /// </summary>
    [HttpGet("{id:int}/seats")]
    [ProducesResponseType(typeof(ApiResponse<AircraftSeatTemplateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSeatTemplate(int id)
    {
        var result = await Mediator.Send(new GetAircraftSeatTemplateQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates specific seats in the aircraft template (Admin only).
    /// </summary>
    [HttpPut("{id:int}/seats")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSeatTemplate(int id, [FromBody] IReadOnlyList<UpdateSeatTemplateDto> seats)
    {
        var result = await Mediator.Send(new UpdateAircraftSeatTemplateCommand(id, seats));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Bulk updates a row range in the aircraft template (Admin only).
    /// </summary>
    [HttpPut("{id:int}/seats/rows")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateRowSeats(int id, [FromBody] UpdateRowSeatsDto dto)
    {
        var command = new UpdateAircraftRowSeatsCommand(id, dto.FromRow, dto.ToRow, dto.SeatClass, dto.BasePriceMultiplier, dto.IsExitRow);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }
}
