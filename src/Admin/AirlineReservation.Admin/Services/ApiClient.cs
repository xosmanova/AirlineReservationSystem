using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirlineReservation.Admin.Models.Common;

namespace AirlineReservation.Admin.Services;

/// <summary>
/// Centralized typed HTTP API client for communication between Admin MVC and the REST API.
/// Configured with strict camelCase and JsonStringEnumConverter to match backend contracts.
/// Cavab gözlənilən formatda oxunmasa, boş model yox, uğursuz cavab qaytarılır və xəta log-a yazılır.
/// </summary>
public class ApiClient : IApiClient
{
    private const string ConnectionErrorMessage = "API servisi ilə əlaqə qurularkən xəta baş verdi. Zəhmət olmasa bir az sonra yenidən cəhd edin.";
    private const string SessionExpiredMessage = "Sessiya müddətiniz bitib. Zəhmət olmasa yenidən daxil olun.";
    private const string InvalidResponseMessageFormat = "API cavabı gözlənilən formatda deyil (HTTP {0}). Xəta qeydə alındı, zəhmət olmasa administratora bildirin.";

    /// <summary>API ilə mübadilədə istifadə olunan JSON parametrləri (müqavilə testləri də bunu istifadə edir).</summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<ApiClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions = JsonOptions;

    public ApiClient(HttpClient httpClient, ILogger<ApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            return await DeserializeApiResponse<T>(response, HttpMethod.Get, endpoint, cancellationToken);
        }
        catch (Exception ex)
        {
            return ConnectionFailure<T>(ex, HttpMethod.Get, endpoint);
        }
    }

    public async Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, data, _jsonOptions, cancellationToken);
            return await DeserializeApiResponse<T>(response, HttpMethod.Post, endpoint, cancellationToken);
        }
        catch (Exception ex)
        {
            return ConnectionFailure<T>(ex, HttpMethod.Post, endpoint);
        }
    }

    public async Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync(endpoint, data, _jsonOptions, cancellationToken);
            return await DeserializeApiResponse<T>(response, HttpMethod.Put, endpoint, cancellationToken);
        }
        catch (Exception ex)
        {
            return ConnectionFailure<T>(ex, HttpMethod.Put, endpoint);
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
            return await DeserializeApiResponse<T>(response, HttpMethod.Delete, endpoint, cancellationToken);
        }
        catch (Exception ex)
        {
            return ConnectionFailure<T>(ex, HttpMethod.Delete, endpoint);
        }
    }

    public async Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return new ApiResponse
                {
                    Success = false,
                    StatusCode = 401,
                    Message = SessionExpiredMessage
                };
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(content))
            {
                try
                {
                    var result = JsonSerializer.Deserialize<ApiResponse>(content, _jsonOptions);
                    if (result is not null)
                    {
                        return result;
                    }
                }
                catch (Exception ex) when (ex is JsonException or NotSupportedException)
                {
                    _logger.LogError(ex,
                        "API cavabı oxunmadı: {Method} {Endpoint} → HTTP {StatusCode}",
                        HttpMethod.Delete, endpoint, (int)response.StatusCode);
                }

                var invalid = InvalidResponse<object>(response);
                return new ApiResponse { Success = false, StatusCode = invalid.StatusCode, Message = invalid.Message };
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
            _logger.LogWarning(ex, "API sorğusu alınmadı: {Method} {Endpoint}", HttpMethod.Delete, endpoint);
            return new ApiResponse
            {
                Success = false,
                StatusCode = 500,
                Message = ConnectionErrorMessage
            };
        }
    }

    private async Task<ApiResponse<T>?> DeserializeApiResponse<T>(
        HttpResponseMessage response,
        HttpMethod method,
        string endpoint,
        CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return new ApiResponse<T>(false, SessionExpiredMessage, default, 401);
        }

        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            return new ApiResponse<T>(
                response.IsSuccessStatusCode,
                response.ReasonPhrase ?? string.Empty,
                default,
                statusCode);
        }

        ApiResponse<T>? result;
        try
        {
            result = JsonSerializer.Deserialize<ApiResponse<T>>(content, _jsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Tip uyğunsuzluğu, JSON olmayan cavab (HTML xəta səhifəsi) və s.
            // Boş model qaytarmırıq: səhifə sıfırlar göstərməsin, xəta görünsün.
            _logger.LogError(ex,
                "API cavabı {ResponseType} tipinə oxunmadı: {Method} {Endpoint} → HTTP {StatusCode}",
                typeof(T).Name, method, endpoint, statusCode);
            return InvalidResponse<T>(response);
        }

        if (result is null)
        {
            _logger.LogError(
                "API cavabı boşdur (null): {Method} {Endpoint} → HTTP {StatusCode}",
                method, endpoint, statusCode);
            return InvalidResponse<T>(response);
        }

        if (result.StatusCode == 0)
        {
            result.StatusCode = statusCode;
        }

        return result;
    }

    private static ApiResponse<T> InvalidResponse<T>(HttpResponseMessage response)
    {
        var statusCode = (int)response.StatusCode;
        // Uğurlu HTTP statusu ilə oxunmayan cavab — upstream səhvidir (502).
        return new ApiResponse<T>(
            false,
            string.Format(InvalidResponseMessageFormat, statusCode),
            default,
            response.IsSuccessStatusCode ? 502 : statusCode);
    }

    private ApiResponse<T> ConnectionFailure<T>(Exception ex, HttpMethod method, string endpoint)
    {
        _logger.LogWarning(ex, "API sorğusu alınmadı: {Method} {Endpoint}", method, endpoint);
        return new ApiResponse<T>(false, ConnectionErrorMessage, default, 500);
    }
}
