using MassageProject.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[ApiController]
public abstract class MongoCrudController<T> : ControllerBase where T : MongoDocument, new()
{
    protected readonly IMongoRepository<T> Repository;

    protected MongoCrudController(IMongoRepository<T> repository) => Repository = repository;

    [HttpGet]
    public virtual async Task<ActionResult<IEnumerable<T>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await Repository.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id}")]
    public virtual async Task<ActionResult<T>> GetById(string id, CancellationToken cancellationToken)
    {
        var item = await Repository.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public virtual async Task<ActionResult<T>> Create([FromBody] T entity, CancellationToken cancellationToken)
    {
        var created = await Repository.CreateAsync(entity, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    public virtual async Task<IActionResult> Update(string id, [FromBody] T entity, CancellationToken cancellationToken)
    {
        var updated = await Repository.UpdateAsync(id, entity, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{id}")]
    public virtual async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var deleted = await Repository.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
