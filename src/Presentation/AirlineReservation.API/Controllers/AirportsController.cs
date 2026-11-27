using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Airport;
using AirlineReservation.Application.Features.Airports.Commands.CreateAirport;
using AirlineReservation.Application.Features.Airports.Commands.DeleteAirport;
using AirlineReservation.Application.Features.Airports.Commands.UpdateAirport;
using AirlineReservation.Application.Features.Airports.Queries.GetAllAirports;
using AirlineReservation.Application.Features.Airports.Queries.GetAirportById;
using AirlineReservation.Application.Features.Airports.Queries.SearchAirports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.API.Controllers;

/// <summary>
/// RESTful Controller for airport lookups, autocomplete search, and administrative management.
/// </summary>
public class AirportsController : BaseApiController
{
    /// <summary>
    /// Searches airports for frontend autocomplete dropdowns by IATA code, city, name, or localized aliases.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AirportDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] string? search, [FromQuery] int limit = 10)
    {
        var result = await Mediator.Send(new SearchAirportsQuery(search, limit));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves all registered airports for catalog display and administration.
    /// </summary>
    [HttpGet("all")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AirportDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await Mediator.Send(new GetAllAirportsQuery());
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves airport details by unique identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AirportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await Mediator.Send(new GetAirportByIdQuery(id));
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Creates a new airport (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AirportDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateAirportDto dto)
    {
        var command = new CreateAirportCommand(dto.IataCode, dto.Name, dto.City, dto.Country, dto.TimeZone, dto.Aliases);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates an existing airport's metadata (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<AirportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAirportDto dto)
    {
        var command = new UpdateAirportCommand(id, dto.Name, dto.City, dto.Country, dto.TimeZone, dto.Aliases);
        var result = await Mediator.Send(command);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Deletes or deactivates an airport if not linked to active flights (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Mediator.Send(new DeleteAirportCommand(id));
        return StatusCode(result.StatusCode, result);
    }
}
