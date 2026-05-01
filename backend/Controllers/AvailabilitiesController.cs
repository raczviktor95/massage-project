using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/availability")]
public sealed class AvailabilitiesController : MongoCrudController<Availability>
{
    public AvailabilitiesController(IMongoRepository<Availability> repository) : base(repository)
    {
    }
}
