using System.Net.Http.Headers;
using System.Security.Claims;

namespace AirlineReservation.Admin.Handlers;

/// <summary>
/// HTTP message handler that intercepts outgoing HttpClient calls to the API
/// and automatically attaches the Bearer JWT token stored in the authenticated user's cookie.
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

        return await base.SendAsync(request, cancellationToken);
    }
}
