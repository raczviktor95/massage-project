using MassageProject.Api.Data;
using MassageProject.Api.Models;

namespace MassageProject.Api.Controllers;

[Route("api/customers")]
public sealed class CustomersController : MongoCrudController<Customer>
{
    public CustomersController(IMongoRepository<Customer> repository) : base(repository)
    {
    }
}
