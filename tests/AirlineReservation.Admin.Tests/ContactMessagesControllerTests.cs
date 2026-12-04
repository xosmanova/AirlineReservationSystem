using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Common;
using AirlineReservation.Admin.Models.Contact;
using AirlineReservation.Admin.Services;
using AirlineReservation.Admin.ViewComponents;
using AirlineReservation.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineReservation.Admin.Tests;

public class ContactMessagesControllerTests
{
    /// <summary>Records every call and returns the response registered for "METHOD endpoint".</summary>
    private sealed class RecordingApiClient : IApiClient
    {
        public List<string> Calls { get; } = [];
        public Dictionary<string, object?> Responses { get; } = [];

        private Task<ApiResponse<T>?> Respond<T>(string method, string endpoint)
        {
            var key = $"{method} {endpoint}";
            Calls.Add(key);
            return Task.FromResult(Responses.GetValueOrDefault(key) as ApiResponse<T>);
        }

        public Task<ApiResponse<T>?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default) => Respond<T>("GET", endpoint);
        public Task<ApiResponse<T>?> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) => Respond<T>("POST", endpoint);
        public Task<ApiResponse<T>?> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) => Respond<T>("PUT", endpoint);
        public Task<ApiResponse<T>?> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default) => Respond<T>("DELETE", endpoint);

        public Task<ApiResponse?> DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
        {
            var key = $"DELETE {endpoint}";
            Calls.Add(key);
            return Task.FromResult(Responses.GetValueOrDefault(key) as ApiResponse);
        }

        public Task<HttpResponseMessage> GetRawAsync(string endpoint, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class NoopTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static ContactMessagesController CreateController(RecordingApiClient client)
    {
        var httpContext = new DefaultHttpContext();
        return new ContactMessagesController(client, NullLogger<ContactMessagesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider())
        };
    }

    private static ContactMessageItemViewModel Item(int id, bool isRead = false) => new()
    {
        Id = id,
        Name = "Nigar",
        Email = "nigar@mail.az",
        Subject = "refund",
        Message = "Bileti qaytarmaq istəyirəm.",
        CreatedAtUtc = new DateTime(2026, 12, 4, 21, 30, 0, DateTimeKind.Utc),
        IsRead = isRead
    };

    private static ApiResponse<T> Ok<T>(T data) => new(true, "OK", data, 200);

    private const string ListAllPage1 = "GET /api/v1/contact?unreadOnly=false&page=1&pageSize=20";
    private const string UnreadCount = "GET /api/v1/contact/unread-count";

    // ---------- Index ----------

    [Fact]
    public async Task Index_RequestsFilteredPage_AndBuildsModel()
    {
        var client = new RecordingApiClient();
        client.Responses["GET /api/v1/contact?unreadOnly=true&page=2&pageSize=20"] = Ok(new PagedContactMessagesViewModel
        {
            Items = [Item(5)],
            TotalCount = 21,
            Page = 2,
            PageSize = 20
        });
        client.Responses[UnreadCount] = Ok(new ContactUnreadCountViewModel { UnreadCount = 21 });

        var result = await CreateController(client).Index(unreadOnly: true, page: 2);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ContactMessagesIndexViewModel>(view.Model);
        Assert.True(model.UnreadOnly);
        Assert.Equal(21, model.UnreadCount);
        Assert.Equal(2, model.Messages.TotalPages);
        Assert.Single(model.Messages.Items);
    }

    [Fact]
    public async Task Index_ApiFailure_ShowsError_AndEmptyList()
    {
        var client = new RecordingApiClient();
        client.Responses[ListAllPage1] = new ApiResponse<PagedContactMessagesViewModel>(false, "API xətası", null, 500);
        var controller = CreateController(client);

        var result = await controller.Index();

        var model = Assert.IsType<ContactMessagesIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Empty(model.Messages.Items);
        Assert.Null(model.UnreadCount);
        Assert.Equal("API xətası", controller.TempData["Error"]);
    }

    [Fact]
    public async Task Index_PageBeyondLast_RedirectsToLastPage()
    {
        var client = new RecordingApiClient();
        client.Responses["GET /api/v1/contact?unreadOnly=false&page=3&pageSize=20"] = Ok(new PagedContactMessagesViewModel
        {
            Items = [],
            TotalCount = 40,
            Page = 3,
            PageSize = 20
        });

        var result = await CreateController(client).Index(page: 3);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ContactMessagesController.Index), redirect.ActionName);
        Assert.Equal(2, redirect.RouteValues!["page"]);
    }

    [Fact]
    public async Task Index_NegativePage_IsClampedToFirst()
    {
        var client = new RecordingApiClient();

        await CreateController(client).Index(page: -4);

        Assert.Equal(ListAllPage1, client.Calls[0]);
    }

    // ---------- Details ----------

    [Fact]
    public async Task Details_MarksAsRead_WithSingleIdempotentCall()
    {
        var client = new RecordingApiClient();
        client.Responses["PUT /api/v1/contact/7/read"] = Ok(Item(7, isRead: true));

        var result = await CreateController(client).Details(7);

        var model = Assert.IsType<ContactMessageItemViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.True(model.IsRead);
        Assert.Equal(["PUT /api/v1/contact/7/read"], client.Calls);
    }

    [Fact]
    public async Task Details_NotFound_RedirectsWithError_KeepingListPosition()
    {
        var client = new RecordingApiClient();
        client.Responses["PUT /api/v1/contact/9/read"] = new ApiResponse<ContactMessageItemViewModel>(false, "Mesaj tapılmadı: ID 9", null, 404);
        var controller = CreateController(client);

        var result = await controller.Details(9, unreadOnly: true, page: 3);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(true, redirect.RouteValues!["unreadOnly"]);
        Assert.Equal(3, redirect.RouteValues["page"]);
        Assert.Equal("Mesaj tapılmadı: ID 9", controller.TempData["Error"]);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_Success_SetsSuccess_AndReturnsToList()
    {
        var client = new RecordingApiClient();
        client.Responses["DELETE /api/v1/contact/4"] = new ApiResponse { Success = true, StatusCode = 200 };
        var controller = CreateController(client);

        var result = await controller.Delete(4, unreadOnly: false, page: 2);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(2, redirect.RouteValues!["page"]);
        Assert.Equal("Mesaj silindi.", controller.TempData["Success"]);
        Assert.Null(controller.TempData["Error"]);
    }

    [Fact]
    public async Task Delete_Failure_SetsError()
    {
        var client = new RecordingApiClient();
        client.Responses["DELETE /api/v1/contact/4"] = new ApiResponse { Success = false, StatusCode = 404, Message = "Mesaj tapılmadı: ID 4" };
        var controller = CreateController(client);

        await controller.Delete(4);

        Assert.Equal("Mesaj tapılmadı: ID 4", controller.TempData["Error"]);
        Assert.Null(controller.TempData["Success"]);
    }

    [Fact]
    public void Delete_RequiresPostAndAntiforgery()
    {
        var method = typeof(ContactMessagesController).GetMethod(nameof(ContactMessagesController.Delete))!;
        Assert.NotNull(method.GetCustomAttributes(typeof(HttpPostAttribute), false).SingleOrDefault());
        Assert.NotNull(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), false).SingleOrDefault());
    }

    // ---------- Sidebar badge ----------

    private static UnreadContactCountViewComponent CreateComponent(RecordingApiClient client)
    {
        var httpContext = new DefaultHttpContext();
        var viewContext = new ViewContext { HttpContext = httpContext };
        return new UnreadContactCountViewComponent(client)
        {
            ViewComponentContext = new ViewComponentContext { ViewContext = viewContext }
        };
    }

    [Fact]
    public async Task UnreadBadge_ReturnsCountFromApi()
    {
        var client = new RecordingApiClient();
        client.Responses[UnreadCount] = Ok(new ContactUnreadCountViewModel { UnreadCount = 3 });

        var result = await CreateComponent(client).InvokeAsync();

        var view = Assert.IsType<ViewViewComponentResult>(result);
        Assert.Equal(3, view.ViewData!.Model);
    }

    [Fact]
    public async Task UnreadBadge_ApiFailure_ShowsNothing_InsteadOfBreakingLayout()
    {
        var client = new RecordingApiClient();
        client.Responses[UnreadCount] = new ApiResponse<ContactUnreadCountViewModel>(false, "xəta", null, 500);

        var result = await CreateComponent(client).InvokeAsync();

        Assert.Equal(0, Assert.IsType<ViewViewComponentResult>(result).ViewData!.Model);
    }

    // ---------- Display helpers ----------

    [Fact]
    public void EveryApiSubject_HasAzerbaijaniLabel()
    {
        foreach (var subject in ContactSubjects.All)
        {
            var label = ContactSubjectDisplay.Get(subject);
            Assert.False(string.Equals(label, subject, StringComparison.Ordinal), $"'{subject}' üçün etiket yoxdur");
        }

        Assert.Equal(ContactSubjects.All.Count, ContactSubjectDisplay.KnownSubjects.Count);
    }

    [Fact]
    public void UnknownSubject_IsShownAsIs()
    {
        Assert.Equal("yeni-mövzu", ContactSubjectDisplay.Get("yeni-mövzu"));
    }

    [Fact]
    public void CreatedAtBaku_IsUtcPlusFour_AcrossMidnight()
    {
        var item = Item(1); // 21:30 UTC
        Assert.Equal(new DateTime(2026, 12, 5, 1, 30, 0), item.CreatedAtBaku);
    }
}
