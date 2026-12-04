using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airport;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Commands.CreateAirport;

public class CreateAirportCommandHandler : IRequestHandler<CreateAirportCommand, ApiResponse<AirportDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public CreateAirportCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirportDto>> Handle(CreateAirportCommand request, CancellationToken cancellationToken)
    {
        var normalizedIata = request.IataCode.Trim().ToUpperInvariant();

        var exists = await _unitOfWork.Airports.AnyAsync(
            a => a.IataCode == normalizedIata && !a.IsDeleted,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException($"'{normalizedIata}' IATA kodlu hava limanı artıq mövcuddur.");
        }

        var airport = new Airport
        {
            IataCode = normalizedIata,
            Name = request.Name.Trim(),
            City = request.City.Trim(),
            Country = request.Country.Trim(),
            TimeZone = request.TimeZone.Trim(),
            Aliases = string.IsNullOrWhiteSpace(request.Aliases) ? null : request.Aliases.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _unitOfWork.Airports.AddAsync(airport, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(airport);
        return ApiResponse<AirportDto>.SuccessResult(dto, "Hava limanı uğurla əlavə edildi.", 201);
    }
}
