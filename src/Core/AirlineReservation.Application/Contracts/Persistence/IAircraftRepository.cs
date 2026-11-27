using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Contracts.Persistence;

public interface IAircraftRepository : IGenericRepository<Aircraft>
{
    Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default);
    Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
}
