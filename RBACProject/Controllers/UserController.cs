using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RBACProject.Data;
using RBACProject.DTOs;
using RBACProject.Models;
using RBACProject.Services;

namespace RBACProject.Controllers;

[ApiController]
public class UserController : ControllerBase
{
    private readonly SafeVaultDbContext _database;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly TokenService _tokenService;

    public UserController(
        SafeVaultDbContext database,
        IPasswordHasher<User> passwordHasher,
        TokenService tokenService)
    {
        _database = database;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    [HttpPost("api/users/register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var username = request.Username!.Trim();
        var email = request.Email!.Trim();
        if (await _database.Users.AnyAsync(user =>
                user.Username == username || user.Email == email))
        {
            return Conflict(new { message = "Username or email is already in use." });
        }

        var user = new User { Username = username, Email = email };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password!);
        _database.Users.Add(user);
        await _database.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { user.Username, user.Email });
    }

    [HttpPost("login")]
    [HttpPost("api/users/login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _database.UsersByUsername(request.Username!.Trim())
            .SingleOrDefaultAsync();

        if (user is null ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password!) ==
            PasswordVerificationResult.Failed)
        {
            return Unauthorized();
        }

        var token = _tokenService.GenerateToken(user.Username, user.Role);
        return Ok(new { token });
    }

    [Authorize]
    [HttpGet("secure-data")]
    [HttpGet("api/users/secure-data")]
    public IActionResult GetSecureData()
    {
        return Ok(new { message = "You have accessed a secure endpoint.", username = User.Identity?.Name });
    }
}
