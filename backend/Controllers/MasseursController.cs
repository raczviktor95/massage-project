using MassageProject.Api.Contracts.Masseurs;
using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Data;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Route("api/masseurs")]
public sealed class MasseursController : MongoCrudController<Masseur>
{
    private readonly IMasseurProfileService _profileService;
    private readonly IAdminMasseurService _adminMasseurService;

    public MasseursController(IMongoRepository<Masseur> repository, IMasseurProfileService profileService, IAdminMasseurService adminMasseurService) : base(repository)
    {
        _profileService = profileService;
        _adminMasseurService = adminMasseurService;
    }

    [Authorize(Roles = "admin")]
    public override Task<ActionResult<Masseur>> Create([FromBody] Masseur entity, CancellationToken cancellationToken)
    {
        return base.Create(entity, cancellationToken);
    }

    [Authorize(Roles = "admin")]
    public override Task<IActionResult> Update(string id, [FromBody] Masseur entity, CancellationToken cancellationToken)
    {
        return base.Update(id, entity, cancellationToken);
    }

    [Authorize(Roles = "admin")]
    public override Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        return base.Delete(id, cancellationToken);
    }

    [Authorize(Roles = "admin")]
    [HttpPost("admin")]
    public async Task<ActionResult<Masseur>> AdminCreate([FromBody] AdminMasseurRequest request, CancellationToken cancellationToken)
    {
        var result = await _adminMasseurService.CreateAsync(request, cancellationToken);
        return result.Status == ServiceResultStatus.Success && result.Value is not null
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : ToActionResult(result);
    }

    [Authorize(Roles = "admin")]
    [HttpPut("admin/{id}")]
    public async Task<IActionResult> AdminUpdate(string id, [FromBody] AdminMasseurRequest request, CancellationToken cancellationToken)
    {
        var result = await _adminMasseurService.UpdateAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("admin/{id}")]
    public async Task<IActionResult> AdminDelete(string id, CancellationToken cancellationToken)
    {
        var result = await _adminMasseurService.DeleteAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "masseur")]
    [HttpGet("me")]
    public Task<ActionResult<Masseur>> GetMe(CancellationToken cancellationToken)
    {
        return GetCurrentProfile(cancellationToken);
    }

    [Authorize(Roles = "masseur")]
    [HttpGet("profile/current")]
    public async Task<ActionResult<Masseur>> GetCurrentProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.GetCurrentProfileAsync(userId, User.GetEmail(), User.GetName(), cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "masseur")]
    [HttpPut("me/description")]
    public Task<IActionResult> UpdateMyDescription([FromBody] UpdateMasseurDescriptionRequest? request, CancellationToken cancellationToken)
    {
        return UpdateCurrentProfileDescription(request, cancellationToken);
    }

    [Authorize(Roles = "masseur")]
    [HttpPut("profile/current/description")]
    public async Task<IActionResult> UpdateCurrentProfileDescription([FromBody] UpdateMasseurDescriptionRequest? request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateCurrentProfileDescriptionAsync(userId, User.GetEmail(), User.GetName(), request, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "masseur")]
    [HttpPut("profile/current/massage-types")]
    public async Task<IActionResult> UpdateCurrentMassageTypes([FromBody] UpdateMasseurMassageTypesRequest? request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateCurrentMassageTypesAsync(userId, User.GetEmail(), User.GetName(), request, cancellationToken);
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
