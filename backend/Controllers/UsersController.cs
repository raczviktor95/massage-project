using MassageProject.Api.Data;
using MassageProject.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace MassageProject.Api.Controllers;

[Authorize(Roles = "admin")]
[Route("api/users")]
public sealed class UsersController : MongoCrudController<User>
{
    public UsersController(IMongoRepository<User> repository) : base(repository)
    {
    }
}
