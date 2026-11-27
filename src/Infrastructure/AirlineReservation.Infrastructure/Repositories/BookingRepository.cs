using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace AirlineReservation.Infrastructure.Repositories;

/// <summary>
/// Specialized repository implementation for Booking operations.
/// </summary>
public class BookingRepository : GenericRepository<Booking>, IBookingRepository
{
    public BookingRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .Where(b => b.Id == id);

        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default)
    {
        var normalizedPnr = pnrCode.Trim().ToUpper();

        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .FirstOrDefaultAsync(b => b.PnrCode.ToUpper() == normalizedPnr, cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default)
    {
        var normalizedPnr = pnrCode.Trim().ToUpper();
        return await _dbSet.AnyAsync(b => b.PnrCode.ToUpper() == normalizedPnr, cancellationToken);
    }

    public async Task<int> CancelBookingAtomicAsync(
        int bookingId,
        decimal refundAmount,
        DateTime cancelledAtUtc,
        CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Where(b => b.Id == bookingId && b.Status != Domain.Enums.BookingStatus.Cancelled)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, Domain.Enums.BookingStatus.Cancelled)
                .SetProperty(b => b.RefundAmount, refundAmount)
                .SetProperty(b => b.CancelledAtUtc, cancelledAtUtc),
                cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetActiveBookingsByFlightIdAsync(int flightId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
            .Where(b => b.Status != Domain.Enums.BookingStatus.Cancelled && b.Tickets.Any(t => t.FlightId == flightId && !t.IsCancelled))
            .ToListAsync(cancellationToken);
    }
}
