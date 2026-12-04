using System.Web;
using AirlineReservation.Admin.Models.Bookings;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

[Authorize(Policy = "AdminOnly")]
public class BookingsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<BookingsController> _logger;
    private const int PageSize = 10;

    public BookingsController(IApiClient apiClient, ILogger<BookingsController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1)
    {
        var queryParams = new List<string>
        {
            $"pageNumber={Math.Max(1, page)}",
            $"pageSize={PageSize}"
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            queryParams.Add($"search={HttpUtility.UrlEncode(search.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            queryParams.Add($"status={HttpUtility.UrlEncode(status.Trim())}");
        }

        if (fromDate.HasValue)
        {
            queryParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        }

        if (toDate.HasValue)
        {
            queryParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        }

        var url = $"/api/v1/bookings?{string.Join("&", queryParams)}";
        var response = await _apiClient.GetAsync<PagedBookingsViewModel>(url);

        var pagedData = response?.Data ?? new PagedBookingsViewModel
        {
            Items = [],
            TotalCount = 0,
            Page = page,
            PageSize = PageSize
        };

        if (response != null && !response.Success)
        {
            TempData["Error"] = response.Message ?? "Rezervasiyaları yükləyərkən xəta baş verdi.";
        }

        var routeParams = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            routeParams["search"] = search;
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            routeParams["status"] = status;
        }

        if (fromDate.HasValue)
        {
            routeParams["fromDate"] = fromDate.Value.ToString("yyyy-MM-dd");
        }

        if (toDate.HasValue)
        {
            routeParams["toDate"] = toDate.Value.ToString("yyyy-MM-dd");
        }

        var viewModel = new BookingsIndexViewModel
        {
            Bookings = pagedData.Items,
            Search = search,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate,
            ConfirmedCount = pagedData.Items.Count(b => b.Status == "Confirmed"),
            CancelledCount = pagedData.Items.Count(b => b.Status == "Cancelled"),
            TotalRevenue = pagedData.Items.Where(b => b.Status == "Confirmed").Sum(b => b.TotalAmount),
            Pagination = new PaginationModel
            {
                CurrentPage = Math.Max(1, pagedData.Page),
                TotalPages = Math.Max(1, pagedData.TotalPages),
                PageSize = PageSize,
                TotalItems = pagedData.TotalCount,
                Action = nameof(Index),
                Controller = "Bookings",
                RouteParams = routeParams
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        const int exportPageSize = 100;
        var baseParams = new List<string>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            baseParams.Add($"search={HttpUtility.UrlEncode(search.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            baseParams.Add($"status={HttpUtility.UrlEncode(status.Trim())}");
        }

        if (fromDate.HasValue)
        {
            baseParams.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        }

        if (toDate.HasValue)
        {
            baseParams.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        }

        var items = new List<AdminBookingItemViewModel>();
        int pageNumber = 1;
        int totalPages = 1;

        while (pageNumber <= totalPages)
        {
            var queryParams = new List<string>(baseParams.Count + 2)
            {
                $"pageNumber={pageNumber}",
                $"pageSize={exportPageSize}"
            };
            queryParams.AddRange(baseParams);

            var url = $"/api/v1/bookings?{string.Join("&", queryParams)}";
            var response = await _apiClient.GetAsync<PagedBookingsViewModel>(url);
            if (response == null || !response.Success || response.Data == null)
            {
                break;
            }

            items.AddRange(response.Data.Items);
            totalPages = Math.Max(1, response.Data.TotalPages);
            if (response.Data.Items.Count < exportPageSize)
            {
                break;
            }

            pageNumber++;
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("PNR,Reys,Hava Yolu,Cixis,Gelis,Ucus Tarixi,Sernisin Sayi,Sernisinler,Email,Telefon,Mebleg (AZN),Qaytarilma (AZN),Status,Yaranma Tarixi");

        foreach (var b in items)
        {
            var pnr = EscapeCsv(b.PnrCode);
            var flight = EscapeCsv(b.FlightNumber);
            var airline = EscapeCsv(b.AirlineName ?? "");
            var dep = EscapeCsv(b.DepartureAirportCode);
            var arr = EscapeCsv(b.ArrivalAirportCode);
            var flightDate = b.DepartureTimeUtc.ToString("yyyy-MM-dd HH:mm");
            var paxCount = b.PassengerCount;
            var paxNames = EscapeCsv(b.PassengerNames ?? "");
            var email = EscapeCsv(b.ContactEmail ?? "");
            var phone = EscapeCsv(b.ContactPhone ?? "");
            var amount = b.TotalAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            var refund = b.RefundAmount?.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) ?? "0.00";
            var bookingStatus = EscapeCsv(b.Status);
            var created = b.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm");

            sb.AppendLine($"{pnr},{flight},{airline},{dep},{arr},{flightDate},{paxCount},{paxNames},{email},{phone},{amount},{refund},{bookingStatus},{created}");
        }

        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"Rezervasiyalar_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "\"\"";
        // Neutralize spreadsheet formula injection (=, +, -, @, tab, CR)
        var safeValue = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            ? $"'{value}"
            : value;
        return $"\"{safeValue.Replace("\"", "\"\"")}\"";
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var response = await _apiClient.GetAsync<BookingDetailsViewModel>($"/api/v1/bookings/{id}");
        if (response == null || !response.Success || response.Data == null)
        {
            TempData["Error"] = response?.Message ?? $"ID-si {id} olan rezervasiya tapılmadı.";
            return RedirectToAction(nameof(Index));
        }

        var model = response.Data;

        // Fetch cancellation refund preview if booking is active
        if (model.Status != "Cancelled")
        {
            try
            {
                var previewResponse = await _apiClient.GetAsync<CancelBookingPreviewViewModel>($"/api/v1/bookings/{id}/cancel-preview");
                if (previewResponse != null && previewResponse.Success && previewResponse.Data != null)
                {
                    model.CancelPreview = previewResponse.Data;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch cancel preview for booking {BookingId}", id);
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var response = await _apiClient.PostAsync<BookingDetailsViewModel>($"/api/v1/bookings/{id}/cancel", null);
        if (response == null || !response.Success)
        {
            TempData["Error"] = response?.Message ?? "Rezervasiyanı ləğv edərkən xəta baş verdi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var pnr = response.Data?.PnrCode ?? id.ToString();
        var refund = response.Data?.RefundAmount;
        if (refund.HasValue && refund.Value > 0)
        {
            TempData["Success"] = $"Rezervasiya ({pnr}) uğurla ləğv edildi. Geri qaytarılan məbləğ: {refund.Value:N2} ₼.";
        }
        else
        {
            TempData["Success"] = $"Rezervasiya ({pnr}) uğurla ləğv edildi.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> BoardingPass(int id, int? ticketId)
    {
        var endpoint = $"/api/v1/bookings/{id}/boarding-pass{(ticketId.HasValue ? $"?ticketId={ticketId.Value}" : "")}";
        try
        {
            var response = await _apiClient.GetRawAsync(endpoint);
            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Boarding pass əldə edilə bilmədi (rezervasiya təsdiqlənməyib və ya tapılmadı).";
                return RedirectToAction(nameof(Details), new { id });
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/pdf";
            var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName
                ?? $"boarding-pass-booking-{id}.pdf";

            return File(bytes, contentType, fileName.Trim('"'));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download boarding pass for booking {BookingId}", id);
            TempData["Error"] = "Boarding pass yüklənərkən sistem xətası baş verdi. Zəhmət olmasa bir az sonra yenidən cəhd edin.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
