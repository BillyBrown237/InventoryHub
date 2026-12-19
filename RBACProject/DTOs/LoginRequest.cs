using System.ComponentModel.DataAnnotations;

namespace RBACProject.DTOs;

public sealed class LoginRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[^\p{Cc}<>]+$")]
    public string? Username { get; init; }

    [Required]
    [StringLength(128)]
    public string? Password { get; init; }
}
