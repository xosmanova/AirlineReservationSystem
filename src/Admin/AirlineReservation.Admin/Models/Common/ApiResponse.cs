namespace AirlineReservation.Admin.Models.Common;

/// <summary>
/// Unified API response wrapper matching the REST API contract.
/// </summary>
/// <typeparam name="T">Payload type</typeparam>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public IReadOnlyList<string>? Errors { get; set; }
    public int StatusCode { get; set; }

    public ApiResponse()
    {
    }

    public ApiResponse(bool success, string message, T? data, int statusCode, IReadOnlyList<string>? errors = null)
    {
        Success = success;
        Message = message;
        Data = data;
        StatusCode = statusCode;
        Errors = errors;
    }
}

/// <summary>
/// Non-generic API response wrapper for endpoints without a data payload.
/// </summary>
public class ApiResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<string>? Errors { get; set; }
    public int StatusCode { get; set; }
}
