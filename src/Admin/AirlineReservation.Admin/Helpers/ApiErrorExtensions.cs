using AirlineReservation.Admin.Models.Common;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Helpers;

public static class ApiErrorExtensions
{
    /// <summary>
    /// API cavabı uğursuzdursa, mesajı TempData["Error"]-a yazır (_AlertsPartial göstərir).
    /// Siyahı səhifələrində istifadə olunur ki, xəta boş siyahı kimi görünməsin.
    /// </summary>
    public static void ShowApiError<T>(this Controller controller, ApiResponse<T>? response, string fallbackMessage)
    {
        if (response is { Success: true })
        {
            return;
        }

        controller.TempData["Error"] = string.IsNullOrWhiteSpace(response?.Message)
            ? fallbackMessage
            : response.Message;
    }
}
