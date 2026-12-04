namespace AirlineReservation.Admin.Tests;

using System.Reflection;
using AirlineReservation.Admin.Controllers;
using AirlineReservation.Admin.Models.Auth;
using Microsoft.AspNetCore.Authorization;
using Xunit;

public class AdminAuthorizationPolicyTests
{
    [Fact]
    public void HomeController_Requires_AdminOnly_Policy()
    {
        var authAttribute = typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authAttribute);
        Assert.Equal("AdminOnly", authAttribute.Policy);
    }

    [Fact]
    public void AccountController_Login_AllowsAnonymous()
    {
        var getLoginMethod = typeof(AccountController).GetMethod(nameof(AccountController.Login), new[] { typeof(string) });
        var postLoginMethod = typeof(AccountController).GetMethod(nameof(AccountController.Login), new[] { typeof(LoginViewModel) });

        Assert.NotNull(getLoginMethod);
        Assert.NotNull(postLoginMethod);

        Assert.NotNull(getLoginMethod.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.NotNull(postLoginMethod.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void AccountController_Logout_Requires_Authorization()
    {
        var logoutMethod = typeof(AccountController).GetMethod(nameof(AccountController.Logout));

        Assert.NotNull(logoutMethod);
        Assert.NotNull(logoutMethod.GetCustomAttribute<AuthorizeAttribute>());
    }
}
