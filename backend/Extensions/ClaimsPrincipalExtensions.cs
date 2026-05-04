using System.Security.Claims;

namespace MassageProject.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public static string? GetRole(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.Role)?.Value;

    public static bool HasRole(this ClaimsPrincipal user, string role) =>
        string.Equals(user.GetRole(), role, StringComparison.OrdinalIgnoreCase);

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.HasRole("admin");

    public static bool IsMasseur(this ClaimsPrincipal user) =>
        user.HasRole("masseur");
}
