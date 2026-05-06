using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Admin;

public sealed class AdminMasseurRequest
{
    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public string? Password { get; set; }

    public bool Active { get; set; } = true;
}
