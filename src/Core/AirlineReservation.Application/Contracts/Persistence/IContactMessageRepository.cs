using AirlineReservation.Application.Common.Models;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Contracts.Persistence;

public interface IContactMessageRepository : IGenericRepository<ContactMessage>
{
    /// <summary>Newest first; filtering and paging run in the database.</summary>
    Task<PagedResult<ContactMessage>> GetPagedAsync(
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(CancellationToken cancellationToken = default);
}
