using AirlineReservation.Admin.Models.Contact;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.ViewComponents;

/// <summary>
/// Sidebar badge with the number of unread contact messages.
/// One API call per admin page; on failure the badge is simply not shown
/// (ApiClient already logs the error) so the layout never breaks.
/// </summary>
public class UnreadContactCountViewComponent : ViewComponent
{
    private readonly IApiClient _apiClient;

    public UnreadContactCountViewComponent(IApiClient apiClient)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var response = await _apiClient.GetAsync<ContactUnreadCountViewModel>(
            "/api/v1/contact/unread-count", HttpContext.RequestAborted);

        var count = response is { Success: true, Data: not null } ? response.Data.UnreadCount : 0;
        return View(count);
    }
}
