using System.ComponentModel.DataAnnotations;

namespace RBACProject.DTOs;

public sealed class RegisterRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[^\p{Cc}<>]+$")]
    public string? Username { get; init; }

    [Required]
    [StringLength(254)]
    [EmailAddress]
    [RegularExpression(@"^[^<>]+$")]
    public string? Email { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string? Password { get; init; }
}
