using AirlineReservation.Application.Common.Models;

namespace AirlineReservation.Application.Common.Interfaces;

public interface IBoardingPassGenerator
{
    Task<byte[]> GenerateBoardingPassPdfAsync(BoardingPassModel model, CancellationToken cancellationToken = default);
}
