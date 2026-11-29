using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Services;

/// <summary>
/// Centralized typed HTTP API client for communication between Admin MVC and the REST API.
/// Configured with strict camelCase and JsonStringEnumConverter to match backend contracts.
/// </summary>
public class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    public async Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            return await DeserializeApiResponse<T>(response, cancellationToken);
        }
        catch (Exception ex)
        {
            return new ApiResponse<T>(false, $"API ilə əlaqə xətası: {ex.Message}", default, 500);
        }
    }

    public async Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, data, _jsonOptions, cancellationToken);
            return await DeserializeApiResponse<T>(response, cancellationToken);
        }
        catch (Exception ex)
        {
            return new ApiResponse<T>(false, $"API ilə əlaqə xətası: {ex.Message}", default, 500);
        }
    }

    public async Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync(endpoint, data, _jsonOptions, cancellationToken);
            return await DeserializeApiResponse<T>(response, cancellationToken);
        }
        catch (Exception ex)
        {
            return new ApiResponse<T>(false, $"API ilə əlaqə xətası: {ex.Message}", default, 500);
        }
    }

    public async Task<HttpResponseMessage> GetRawAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        return await _httpClient.GetAsync(endpoint, cancellationToken);
    }

    public async Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            return await DeserializeApiResponse<T>(response, cancellationToken);
        }
        catch (Exception ex)
        {
            return new ApiResponse<T>(false, $"API ilə əlaqə xətası: {ex.Message}", default, 500);
        }
    }

    public async Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(content))
            {
                return JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
            }

            return new ApiResponse
            {
                Success = response.IsSuccessStatusCode,
                StatusCode = (int)response.StatusCode,
                Message = response.IsSuccessStatusCode ? "Əməliyyat uğurla tamamlandı." : "Xəta baş verdi."
            };
        }
        catch (Exception ex)
        {
            return new ApiResponse
            {
                Success = false,
                StatusCode = 500,
                Message = $"API ilə əlaqə xətası: {ex.Message}"
            };
        }
    }

    private async Task<ApiResponse<T>?> DeserializeApiResponse<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            return new ApiResponse<T>(
                response.IsSuccessStatusCode,
                response.ReasonPhrase ?? string.Empty,
                default,
                (int)response.StatusCode);
        }

        try
        {
            var result = JsonSerializer.Deserialize<ApiResponse<T>>(content, _jsonOptions);
            if (result != null)
            {
                if (result.StatusCode == 0)
                {
                    result.StatusCode = (int)response.StatusCode;
                }
                return result;
            }
        }
        catch
        {
            // Fallback: payload may be direct T
            try
            {
                var directData = JsonSerializer.Deserialize<T>(content, _jsonOptions);
                return new ApiResponse<T>(
                    response.IsSuccessStatusCode,
                    response.IsSuccessStatusCode ? "Uğurlu" : "Xəta",
                    directData,
                    (int)response.StatusCode);
            }
            catch
            {
                // ignored
            }
        }

        return new ApiResponse<T>(
            response.IsSuccessStatusCode,
            content,
            default,
            (int)response.StatusCode);
    }
}
