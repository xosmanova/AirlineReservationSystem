using System.Net;
using System.Text;
using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Dashboard;
using AirlineReservation.Admin.Models.Routes;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineReservation.Admin.Tests;

/// <summary>
/// Cavab oxunmayanda ApiClient boş model yox, uğursuz cavab qaytarmalı, xətanı log-a yazmalı,
/// səhifə isə TempData["Error"] göstərməlidir.
/// </summary>
public class ApiClientErrorHandlingTests
{
    private sealed class RouteShape
    {
        public int FlightCount { get; set; }
    }

    [Fact]
    public async Task GetAsync_TypeMismatch_ReturnsFailure_AndLogsError()
    {
        // flightCount int gözlənilir, API string göndərir.
        var (client, logger) = CreateClient("""{"success":true,"message":"OK","statusCode":200,"data":{"flightCount":"beş"}}""");

        var result = await client.GetAsync<RouteShape>("/api/v1/flights/routes");

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(502, result.StatusCode);
        Assert.Contains("gözlənilən formatda deyil", result.Message);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.NotNull(entry.Exception);
        Assert.Contains("/api/v1/flights/routes", entry.Message);
        Assert.Contains(nameof(RouteShape), entry.Message);
    }

    [Fact]
    public async Task GetAsync_ListExpected_ObjectReceived_ReturnsFailure()
    {
        // Əvvəl bu halda "birbaşa T" fallback-ı işləyirdi; indi uğursuz cavab olmalıdır.
        var (client, _) = CreateClient("""{"success":true,"message":"OK","statusCode":200,"data":{"flightCount":5}}""");

        var result = await client.GetAsync<List<RouteShape>>("/api/v1/flights/routes");

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task GetAsync_HtmlErrorPage_DoesNotLeakRawContentIntoMessage()
    {
        var (client, logger) = CreateClient("<html><body>Bad Gateway</body></html>", HttpStatusCode.BadGateway, "text/html");

        var result = await client.GetAsync<RouteShape>("/api/v1/flights/routes");

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal(502, result.StatusCode);
        Assert.DoesNotContain("<html>", result.Message);
        Assert.Single(logger.Entries);
    }

    [Fact]
    public async Task GetAsync_NullBody_ReturnsFailure()
    {
        var (client, logger) = CreateClient("null");

        var result = await client.GetAsync<RouteShape>("/api/v1/flights/routes");

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Single(logger.Entries);
    }

    [Fact]
    public async Task DeleteAsync_InvalidJson_ReturnsFailure_AndLogsError()
    {
        var (client, logger) = CreateClient("""{"success":"bəli"}""");

        var result = await client.DeleteAsync("/api/v1/airlines/1");

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("gözlənilən formatda deyil", result.Message);
        Assert.Equal(LogLevel.Error, Assert.Single(logger.Entries).Level);
    }

    [Fact]
    public async Task GetAsync_ValidEnvelope_StillSucceeds_WithoutLogging()
    {
        var (client, logger) = CreateClient("""{"success":true,"message":"OK","statusCode":200,"data":{"flightCount":5}}""");

        var result = await client.GetAsync<RouteShape>("/api/v1/flights/routes");

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(5, result.Data!.FlightCount);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task RoutesPage_ShowsError_InsteadOfEmptyList_WhenResponseCannotBeRead()
    {
        var (client, _) = CreateClient("""{"success":true,"message":"OK","statusCode":200,"data":{"unexpected":"object"}}""");
        var controller = new RoutesController(client, NullLogger<RoutesController>.Instance);
        var tempData = AttachTempData(controller);

        var result = await controller.Index();

        Assert.IsType<ViewResult>(result);
        Assert.Contains("gözlənilən formatda deyil", tempData["Error"] as string);
    }

    [Fact]
    public async Task DashboardPage_ShowsError_InsteadOfZeros_WhenResponseCannotBeRead()
    {
        var (client, _) = CreateClient("""{"success":true,"message":"OK","statusCode":200,"data":{"totalTicketsSold":"çox"}}""");
        var controller = new HomeController(client, NullLogger<HomeController>.Instance);
        var tempData = AttachTempData(controller);

        var result = await controller.Index(null, null);

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<DashboardViewModel>(view.Model);
        Assert.Contains("gözlənilən formatda deyil", tempData["Error"] as string);
    }

    private static (ApiClient Client, ListLogger<ApiClient> Logger) CreateClient(
        string body,
        HttpStatusCode status = HttpStatusCode.OK,
        string mediaType = "application/json")
    {
        var logger = new ListLogger<ApiClient>();
        var http = new HttpClient(new StaticHandler(body, status, mediaType))
        {
            BaseAddress = new Uri("http://localhost")
        };
        return (new ApiClient(http, logger), logger);
    }

    private static TempDataDictionary AttachTempData(Controller controller)
    {
        var httpContext = new DefaultHttpContext();
        var tempData = new TempDataDictionary(httpContext, new NoopTempDataProvider());
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = tempData;
        return tempData;
    }

    private sealed class StaticHandler(string body, HttpStatusCode status, string mediaType) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType)
            });
    }

    private sealed class NoopTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception), exception));
    }
}
