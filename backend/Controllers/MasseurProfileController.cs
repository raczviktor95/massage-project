using MassageProject.Api.Contracts.Masseurs;
using MassageProject.Api.Extensions;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Authorize(Roles = "masseur")]
[ApiController]
[Route("api/masseur-profile")]
public sealed class MasseurProfileController : ControllerBase
{
    private readonly IMasseurProfileService _profileService;

    public MasseurProfileController(IMasseurProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<ActionResult<Masseur>> Get(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.GetCurrentProfileAsync(userId, User.GetEmail(), User.GetName(), cancellationToken);
        return result.Value is null ? NotFound(new { result.Message }) : Ok(result.Value);
    }

    [HttpPut("description")]
    public async Task<IActionResult> UpdateDescription([FromBody] UpdateMasseurDescriptionRequest? request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateCurrentProfileDescriptionAsync(userId, User.GetEmail(), User.GetName(), request, cancellationToken);
        return result.Status == ServiceResultStatus.Success
            ? NoContent()
            : NotFound(new { result.Message });
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateMasseurProfileRequest? request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateCurrentProfileAsync(userId, User.GetEmail(), User.GetName(), request, cancellationToken);
        return result.Status == ServiceResultStatus.Success
            ? NoContent()
            : NotFound(new { result.Message });
    }

    [HttpPut("massage-types")]
    public async Task<IActionResult> UpdateMassageTypes([FromBody] UpdateMasseurMassageTypesRequest? request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _profileService.UpdateCurrentMassageTypesAsync(userId, User.GetEmail(), User.GetName(), request, cancellationToken);
        return result.Status == ServiceResultStatus.Success
            ? NoContent()
            : NotFound(new { result.Message });
    }
}
