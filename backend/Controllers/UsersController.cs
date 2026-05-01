using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/users")]
public sealed class UsersController : MongoCrudController<User>
{
    public UsersController(IMongoRepository<User> repository) : base(repository)
    {
    }
}
