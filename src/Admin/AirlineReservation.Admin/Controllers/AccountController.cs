using System.Security.Claims;
using AirlineReservation.Admin.Helpers;
using AirlineReservation.Admin.Models.Auth;
using AirlineReservation.Admin.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineReservation.Admin.Controllers;

public class AccountController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IApiClient apiClient, ILogger<AccountController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var loginPayload = new
        {
            email = model.Email.Trim(),
            password = model.Password
        };

        var response = await _apiClient.PostAsync<AuthResponseDto>("/api/v1/auth/login", loginPayload);

        if (response == null || !response.Success || response.Data == null)
        {
            var errorMessage = response?.Message ?? "Giriş uğursuz oldu. E-poçt və ya şifrə yanlışdır.";
            if (response?.Errors != null && response.Errors.Count > 0)
            {
                foreach (var err in response.Errors)
                {
                    ModelState.AddModelError(string.Empty, err);
                }
            }
            else
            {
                ModelState.AddModelError(string.Empty, errorMessage);
            }
            return View(model);
        }

        var authData = response.Data;
        var userRoles = authData.User.Roles ?? new List<string>();

        // Strict Admin Role Verification
        if (!userRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Qeyri-admin istifadəçi admin panelə daxil olmağa cəhd etdi: {Email}", LogMask.Email(model.Email));
            ModelState.AddModelError(string.Empty, "Bu hesabın Admin panelinə daxil olmaq hüququ yoxdur. Yalnız Admin heyəti daxil ola bilər.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, authData.User.Id.ToString()),
            new(ClaimTypes.Name, $"{authData.User.FirstName} {authData.User.LastName}".Trim()),
            new(ClaimTypes.Email, authData.User.Email),
            new(ClaimTypes.Role, "Admin"),
            new("jwt_token", authData.AccessToken)
        };

        foreach (var role in userRoles)
        {
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = authData.ExpiresAtUtc > DateTime.UtcNow ? authData.ExpiresAtUtc : DateTime.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        _logger.LogInformation("Admin uğurla daxil oldu: {Email}", LogMask.Email(model.Email));
        TempData["Success"] = $"Xoş gəlmisiniz, {authData.User.FirstName}!";

        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Sistemdən uğurla çıxış etdiniz.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
