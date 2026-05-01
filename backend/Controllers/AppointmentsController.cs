using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/appointments")]
public sealed class AppointmentsController : MongoCrudController<Appointment>
{
    public AppointmentsController(IMongoRepository<Appointment> repository) : base(repository)
    {
    }
}
