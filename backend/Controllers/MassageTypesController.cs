using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/massage-types")]
public sealed class MassageTypesController : MongoCrudController<MassageType>
{
    public MassageTypesController(IMongoRepository<MassageType> repository) : base(repository)
    {
    }
}
