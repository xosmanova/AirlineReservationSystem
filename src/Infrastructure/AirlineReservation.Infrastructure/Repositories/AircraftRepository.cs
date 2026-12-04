using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace AirlineReservation.Infrastructure.Repositories;

public class AircraftRepository : GenericRepository<Aircraft>, IAircraftRepository
{
    public AircraftRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Airline)
            .OrderBy(a => a.Model)
            .ThenBy(a => a.TailNumber)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Airline)
            .Include(a => a.Seats)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }
}
