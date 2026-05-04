using MassageProject.Api.Contracts.Auth;
using MassageProject.Api.Models;
using MassageProject.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly IMongoCollection<User> _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(IMongoDatabase database, IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService)
    {
        _users = database.GetCollection<User>("users");
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUsername = request.Username.Trim();

        var emailExists = await _users.Find(x => x.Email == normalizedEmail).AnyAsync(cancellationToken);
        if (emailExists)
        {
            return Conflict(new { message = "Ez a felhasználónév már foglalt." });
        }

        var user = new User
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = "customer",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _users.InsertOneAsync(user, cancellationToken: cancellationToken);

        var (token, expiresAtUtc) = _jwtTokenService.CreateToken(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id ?? string.Empty,
            Email = user.Email,
            Role = user.Role
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _users.Find(x => x.Email == normalizedEmail).FirstOrDefaultAsync(cancellationToken);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Hibás email vagy jelszó." });
        }

        var (token, expiresAtUtc) = _jwtTokenService.CreateToken(user);
        return Ok(new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id ?? string.Empty,
            Email = user.Email,
            Role = user.Role
        });
    }
}
