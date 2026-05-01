using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/masseurs")]
public sealed class MasseursController : MongoCrudController<Masseur>
{
    public MasseursController(IMongoRepository<Masseur> repository) : base(repository)
    {
    }
}
