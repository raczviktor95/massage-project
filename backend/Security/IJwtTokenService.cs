using MassageProject.Api.Models;

namespace MassageProject.Api.Security;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(User user);
}
