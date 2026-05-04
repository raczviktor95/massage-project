using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Route("api/massage-types")]
public sealed class MassageTypesController : MongoCrudController<MassageType>
{
    private readonly IMassageTypeService _massageTypes;

    public MassageTypesController(IMongoRepository<MassageType> repository, IMassageTypeService massageTypes) : base(repository)
    {
        _massageTypes = massageTypes;
    }

    [HttpGet]
    public override async Task<ActionResult<IEnumerable<MassageType>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _massageTypes.ListPublicAsync(cancellationToken);
        return Ok(items);
    }

    [Authorize(Roles = "admin")]
    [HttpGet("admin")]
    public async Task<ActionResult<IEnumerable<MassageType>>> GetAdmin(CancellationToken cancellationToken)
    {
        var items = await _massageTypes.ListAllAsync(cancellationToken);
        return Ok(items);
    }

    [Authorize(Roles = "masseur")]
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<MassageType>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var items = await _massageTypes.ListForMasseurAsync(userId, cancellationToken);
        return Ok(items);
    }

    [Authorize(Roles = "admin")]
    [HttpPost]
    public override async Task<ActionResult<MassageType>> Create([FromBody] MassageType entity, CancellationToken cancellationToken)
    {
        var result = await _massageTypes.CreateAsync(entity, cancellationToken);
        return result.Status == ServiceResultStatus.Success && result.Value is not null
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToActionResult(result);
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id}")]
    public override async Task<IActionResult> Update(string id, [FromBody] MassageType entity, CancellationToken cancellationToken)
    {
        var result = await _massageTypes.UpdateAsync(id, entity, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public override async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var result = await _massageTypes.DeleteAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Success => result.Value is null ? NotFound() : Ok(result.Value),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    private IActionResult ToActionResult(ServiceResult result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Success => NoContent(),
            ServiceResultStatus.BadRequest => BadRequest(Message(result.Message)),
            ServiceResultStatus.Conflict => Conflict(Message(result.Message)),
            ServiceResultStatus.Forbid => Forbid(),
            _ => NotFound(Message(result.Message))
        };
    }

    private static object Message(string? message) => new { message };
}
