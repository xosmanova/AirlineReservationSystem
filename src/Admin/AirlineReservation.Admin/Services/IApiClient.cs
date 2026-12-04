using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Services;

public interface IApiClient
{
    Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default);
    Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default);
    Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default);
    Task<HttpResponseMessage> GetRawAsync(string endpoint, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
