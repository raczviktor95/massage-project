using MassageProject.Api.Data;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace MassageProject.Api.Controllers;

[Authorize(Roles = "masseur,admin")]
[Route("api/customers")]
public sealed class CustomersController : MongoCrudController<Customer>
{
    private readonly IMongoCollection<User> _users;

    public CustomersController(IMongoRepository<Customer> repository, IMongoDatabase database) : base(repository)
    {
        _users = database.GetCollection<User>("users");
    }

    [HttpGet]
    public override async Task<ActionResult<IEnumerable<Customer>>> GetAll(CancellationToken cancellationToken)
    {
        var profiles = await Repository.GetAllAsync(cancellationToken);
        var customerUsers = await _users
            .Find(x => x.Role == "customer")
            .ToListAsync(cancellationToken);

        var profilesByUserId = profiles
            .Where(profile => !string.IsNullOrWhiteSpace(profile.UserId))
            .ToDictionary(profile => profile.UserId!, profile => profile);

        foreach (var user in customerUsers.Where(user => !string.IsNullOrWhiteSpace(user.Id)))
        {
            if (profilesByUserId.ContainsKey(user.Id!))
            {
                continue;
            }

            var (firstName, lastName) = SplitName(user.Username);
            profiles.Add(new Customer
            {
                Id = user.Id,
                UserId = user.Id,
                FirstName = firstName,
                LastName = lastName,
                Email = user.Email,
                Phone = string.Empty,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            });
        }

        return Ok(profiles
            .OrderBy(profile => profile.FirstName)
            .ThenBy(profile => profile.LastName)
            .ThenBy(profile => profile.Email));
    }

    private static (string FirstName, string LastName) SplitName(string username)
    {
        var parts = username.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => ("Vendeg", "Vendeg"),
            1 => (parts[0], string.Empty),
            _ => (parts[0], string.Join(' ', parts.Skip(1)))
        };
    }
}
