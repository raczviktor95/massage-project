using MassageProject.Api.Contracts.Auth;
using MassageProject.Api.Models;
using MassageProject.Api.Security;
using MongoDB.Driver;

namespace MassageProject.Api.Services;

public sealed class AuthService : IAuthService
{
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Customer> _customers;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(IMongoDatabase database, IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService)
    {
        _users = database.GetCollection<User>("users");
        _customers = database.GetCollection<Customer>("customers");
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUsername = request.Username.Trim();

        var emailExists = await _users.Find(x => x.Email == normalizedEmail).AnyAsync(cancellationToken);
        if (emailExists)
        {
            return ServiceResult<AuthResponse>.Conflict("Ez az email cim mar foglalt.");
        }

        var customerEmailExists = await _customers.Find(x => x.Email == normalizedEmail).AnyAsync(cancellationToken);
        if (customerEmailExists)
        {
            return ServiceResult<AuthResponse>.Conflict("Ez az email cim mar foglalt.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = "customer",
            CreatedAt = now,
            UpdatedAt = now
        };

        await _users.InsertOneAsync(user, cancellationToken: cancellationToken);

        var (firstName, lastName) = SplitCustomerName(normalizedUsername);
        await _customers.InsertOneAsync(new Customer
        {
            UserId = user.Id,
            FirstName = firstName,
            LastName = lastName,
            Email = normalizedEmail,
            Phone = request.Phone.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        }, cancellationToken: cancellationToken);

        return ServiceResult<AuthResponse>.Success(CreateResponse(user));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _users.Find(x => x.Email == normalizedEmail).FirstOrDefaultAsync(cancellationToken);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return ServiceResult<AuthResponse>.Unauthorized("Hibas email vagy jelszo.");
        }

        return ServiceResult<AuthResponse>.Success(CreateResponse(user));
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAtUtc) = _jwtTokenService.CreateToken(user);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id ?? string.Empty,
            Email = user.Email,
            Role = user.Role
        };
    }

    private static (string FirstName, string LastName) SplitCustomerName(string username)
    {
        var parts = username.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => ("Vendeg", "Vendeg"),
            1 => (parts[0], parts[0]),
            _ => (parts[0], string.Join(' ', parts.Skip(1)))
        };
    }
}
