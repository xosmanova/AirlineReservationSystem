using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.Contracts.Persistence;

public interface IReviewRepository : IGenericRepository<Review>
{
    Task<IReadOnlyList<Review>> GetApprovedReviewsAsync(int limit = 10, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Review>> GetPendingReviewsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Review>> GetAllReviewsAsync(ReviewStatus? status = null, CancellationToken cancellationToken = default);
}
