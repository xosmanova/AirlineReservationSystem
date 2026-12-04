using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airline;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.CreateAirline;

public class CreateAirlineCommandHandler : IRequestHandler<CreateAirlineCommand, ApiResponse<AirlineDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public CreateAirlineCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirlineDto>> Handle(CreateAirlineCommand request, CancellationToken cancellationToken)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var exists = await _unitOfWork.Airlines.AnyAsync(
            a => a.Code == normalizedCode && !a.IsDeleted,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException($"'{normalizedCode}' kodlu aviaşirkət artıq mövcuddur.");
        }

        var airline = new Airline
        {
            Code = normalizedCode,
            Name = request.Name.Trim(),
            LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _unitOfWork.Airlines.AddAsync(airline, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(airline);
        return ApiResponse<AirlineDto>.SuccessResult(dto, "Aviaşirkət uğurla yaradıldı.", 201);
    }
}
