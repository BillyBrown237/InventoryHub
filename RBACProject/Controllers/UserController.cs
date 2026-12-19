using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RBACProject.DTOs;
using RBACProject.Models;
using RBACProject.Services;

namespace RBACProject.Controllers;

[ApiController]
public class UserController : ControllerBase
{
    private static readonly List<User> Users =
    [
        new User { Username = "admin", Password = "admin123" },
        new User { Username = "user", Password = "user123" }
    ];

    private readonly TokenService _tokenService;

    public UserController(TokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Username and password are required." });
        }

        var user = Users.FirstOrDefault(u =>
            string.Equals(u.Username, request.Username, StringComparison.OrdinalIgnoreCase) &&
            u.Password == request.Password);

        if (user is null)
        {
            return Unauthorized();
        }

        var token = _tokenService.GenerateToken(user.Username);
        return Ok(new { token });
    }

    [Authorize]
    [HttpGet("secure-data")]
    public IActionResult GetSecureData()
    {
        return Ok(new { message = "You have accessed a secure endpoint.", username = User.Identity?.Name });
    }
}
