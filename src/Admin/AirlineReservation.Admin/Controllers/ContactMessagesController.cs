using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Contact;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

/// <summary>
/// Inbox for messages sent from the public contact form.
/// </summary>
[Authorize(Policy = "AdminOnly")]
public class ContactMessagesController : Controller
{
    public const int PageSize = 20;
    private const string ApiBase = "/api/v1/contact";

    private readonly IApiClient _apiClient;
    private readonly ILogger<ContactMessagesController> _logger;

    public ContactMessagesController(IApiClient apiClient, ILogger<ContactMessagesController> logger)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool unreadOnly = false, int page = 1)
    {
        page = Math.Max(1, page);

        var response = await _apiClient.GetAsync<PagedContactMessagesViewModel>(
            $"{ApiBase}?unreadOnly={(unreadOnly ? "true" : "false")}&page={page}&pageSize={PageSize}");
        this.ShowApiError(response, "Mesajları yükləmək mümkün olmadı.");

        var messages = response is { Success: true, Data: not null }
            ? response.Data
            : new PagedContactMessagesViewModel { Page = page, PageSize = PageSize };

        // E.g. the last message of the last page was deleted or read: go to the new last page.
        if (messages.Items.Count == 0 && messages.TotalPages > 0 && page > messages.TotalPages)
        {
            return RedirectToAction(nameof(Index), new { unreadOnly, page = messages.TotalPages });
        }

        var countResponse = await _apiClient.GetAsync<ContactUnreadCountViewModel>($"{ApiBase}/unread-count");

        return View(new ContactMessagesIndexViewModel
        {
            Messages = messages,
            UnreadOnly = unreadOnly,
            UnreadCount = countResponse is { Success: true, Data: not null } ? countResponse.Data.UnreadCount : null
        });
    }

    /// <summary>
    /// Opening a message marks it as read. PUT /read is idempotent and returns the message,
    /// so one call both loads and marks it.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Details(int id, bool unreadOnly = false, int page = 1)
    {
        var response = await _apiClient.PutAsync<ContactMessageItemViewModel>($"{ApiBase}/{id}/read");
        if (response is not { Success: true, Data: not null })
        {
            TempData["Error"] = string.IsNullOrWhiteSpace(response?.Message)
                ? "Mesaj tapılmadı."
                : response.Message;
            return RedirectToAction(nameof(Index), new { unreadOnly, page });
        }

        ViewData["ReturnUnreadOnly"] = unreadOnly;
        ViewData["ReturnPage"] = page;
        return View(response.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, bool unreadOnly = false, int page = 1)
    {
        var response = await _apiClient.DeleteAsync($"{ApiBase}/{id}");
        if (response is { Success: true })
        {
            TempData["Success"] = "Mesaj silindi.";
        }
        else
        {
            _logger.LogWarning("Contact message {MessageId} could not be deleted: {Message}", id, response?.Message);
            TempData["Error"] = string.IsNullOrWhiteSpace(response?.Message)
                ? "Mesajı silmək mümkün olmadı."
                : response.Message;
        }

        return RedirectToAction(nameof(Index), new { unreadOnly, page });
    }
}
