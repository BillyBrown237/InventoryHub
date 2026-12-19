using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RBACProject.Controllers;
using RBACProject.Data;
using RBACProject.DTOs;
using RBACProject.Models;
using RBACProject.Services;
using Xunit;

namespace RBACProject.Tests;

public sealed class UserControllerSecurityTests
{
    [Fact]
    public void RegisterRejectsMarkupInUsername()
    {
        var request = new RegisterRequest
        {
            Username = "<script>alert(1)</script>",
            Email = "safe@example.com",
            Password = "long-enough-password"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void RegisterRejectsMarkupInEmail()
    {
        var request = new RegisterRequest
        {
            Username = "safe.user",
            Email = "xss<script>alert(1)</script>@example.com",
            Password = "long-enough-password"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void LoginRejectsMarkupInUsername()
    {
        var request = new LoginRequest
        {
            Username = "<img src=x onerror=alert(1)>",
            Password = "irrelevant"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public async Task LoginTreatsSqlInjectionUsernameAsData()
    {
        await using var database = CreateInMemoryDatabase();
        var controller = CreateController(database);
        var registration = await controller.Register(new RegisterRequest
        {
            Username = "safe.user",
            Email = "safe@example.com",
            Password = "long-enough-password"
        });
        Assert.IsType<ObjectResult>(registration);

        var request = new LoginRequest { Username = "' OR '1'='1", Password = "anything" };
        Assert.True(IsValid(request));

        var result = await controller.Login(request);

        Assert.IsType<UnauthorizedResult>(result);
        Assert.Single(await database.Users.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RegisteredUserCanLogIn()
    {
        await using var database = CreateInMemoryDatabase();
        var controller = CreateController(database);
        await controller.Register(new RegisterRequest
        {
            Username = "safe.user",
            Email = "safe@example.com",
            Password = "long-enough-password"
        });
        Assert.Equal("User", (await database.Users.SingleAsync(TestContext.Current.CancellationToken)).Role);

        var result = await controller.Login(new LoginRequest
        {
            Username = "safe.user",
            Password = "long-enough-password"
        });

        var response = Assert.IsType<OkObjectResult>(result);
        var token = JsonSerializer.SerializeToElement(response.Value).GetProperty("token").GetString()!;
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(jwt.Claims, claim =>
            (claim.Type == ClaimTypes.Role || claim.Type == "role") && claim.Value == "User");
    }

    [Fact]
    public async Task LoginRejectsAnIncorrectPassword()
    {
        await using var database = CreateInMemoryDatabase();
        var controller = CreateController(database);
        await controller.Register(new RegisterRequest
        {
            Username = "safe.user",
            Email = "safe@example.com",
            Password = "long-enough-password"
        });

        var result = await controller.Login(new LoginRequest
        {
            Username = "safe.user",
            Password = "wrong-password"
        });

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public void LoginQueryBindsSqlInjectionValueAsParameter()
    {
        var options = new DbContextOptionsBuilder<SafeVaultDbContext>()
            .UseSqlServer("Server=localhost;Database=SafeVault;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var database = new SafeVaultDbContext(options);

        var sql = database.UsersByUsername("' OR '1'='1").ToQueryString();

        Assert.Contains("[u].[Username] = @username", sql);
        Assert.DoesNotContain("WHERE [u].[Username] = N'", sql);
    }

    private static SafeVaultDbContext CreateInMemoryDatabase()
    {
        var options = new DbContextOptionsBuilder<SafeVaultDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SafeVaultDbContext(options);
    }

    private static UserController CreateController(SafeVaultDbContext database)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "test-secret-key-with-at-least-32-characters",
                ["JwtSettings:Issuer"] = "SafeVaultTests",
                ["JwtSettings:Audience"] = "SafeVaultTests",
                ["JwtSettings:ExpirationMinutes"] = "5"
            })
            .Build();

        return new UserController(
            database,
            new PasswordHasher<User>(),
            new TokenService(configuration));
    }

    private static bool IsValid(object instance)
    {
        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(
            instance,
            new ValidationContext(instance),
            results,
            validateAllProperties: true);
    }
}
