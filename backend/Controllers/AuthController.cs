using MassageProject.Api.Contracts.Auth;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Success => result.Value is null ? NotFound() : Ok(result.Value),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Unauthorized => Unauthorized(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    private static object Message(string? message) => new { message };
}
