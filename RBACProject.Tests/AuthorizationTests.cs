using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using RBACProject.Controllers;
using Xunit;

namespace RBACProject.Tests;

public sealed class AuthorizationTests
{
    [Fact]
    public async Task AdminDashboardAllowsAdminsAndRejectsRegularUsers()
    {
        var attribute = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();
        var roles = attribute?.Roles ?? throw new InvalidOperationException(
            "The admin dashboard must declare an authorization role.");
        Assert.Equal("Admin", roles);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var requirement = new RolesAuthorizationRequirement(roles.Split(','));

        var admin = PrincipalWithRole("Admin");
        var user = PrincipalWithRole("User");

        Assert.True((await authorization.AuthorizeAsync(admin, null, requirement)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(user, null, requirement)).Succeeded);
    }

    private static ClaimsPrincipal PrincipalWithRole(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));
}
