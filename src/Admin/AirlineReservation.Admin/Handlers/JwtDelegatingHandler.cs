using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AirlineReservation.Admin.Handlers;

/// <summary>
/// HTTP message handler that intercepts outgoing HttpClient calls to the API,
/// attaches the Bearer JWT token stored in the authenticated user's cookie,
/// and signs out the local cookie session if the API returns 401 Unauthorized.
/// </summary>
public class JwtDelegatingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public JwtDelegatingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            // Find JWT token stored in user claims
            var token = httpContext.User.FindFirst("jwt_token")?.Value
                     ?? httpContext.User.FindFirst("access_token")?.Value
                     ?? httpContext.User.FindFirst(ClaimTypes.Authentication)?.Value;

            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized
            && httpContext?.User?.Identity?.IsAuthenticated == true
            && httpContext.RequestServices?.GetService(typeof(IAuthenticationService)) != null)
        {
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        return response;
    }
}
