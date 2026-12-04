using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airline;
using AirlineReservation.Application.Features.Airlines.Commands.CreateAirline;
using AirlineReservation.Application.Features.Airlines.Commands.DeleteAirline;
using AirlineReservation.Application.Features.Airlines.Commands.UpdateAirline;
using AirlineReservation.Application.Features.Airlines.Queries.GetAllAirlines;
using AirlineReservation.Application.Features.Airlines.Queries.GetAirlineById;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// RESTful Controller for airline carrier metadata and catalog operations.
/// </summary>
public class AirlinesController : BaseApiController
{
    /// <summary>
    /// Retrieves all active airline carriers for flight filtering and catalog display.
    /// </summary>
    /// <returns>Standardized ApiResponse containing all registered airlines.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AirlineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await Mediator.Send(new GetAllAirlinesQuery());
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves a single airline carrier by unique identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AirlineDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await Mediator.Send(new GetAirlineByIdQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Creates a new airline carrier (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AirlineDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateAirlineDto dto)
    {
        var command = new CreateAirlineCommand(dto.Code, dto.Name, dto.LogoUrl);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates an existing airline carrier's details (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AirlineDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAirlineDto dto)
    {
        var command = new UpdateAirlineCommand(id, dto.Name, dto.LogoUrl);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Deletes or deactivates an airline carrier if not referenced by flights/aircraft (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Mediator.Send(new DeleteAirlineCommand(id));
        return StatusCode(result.StatusCode, result);
    }
}
