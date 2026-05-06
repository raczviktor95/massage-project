using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Auth;

public sealed class RegisterRequest
{
    [Required]
    [MinLength(2)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [Compare("Password", ErrorMessage = "A jelszavak nem egyeznek.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "customer";
}
