using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MassageProject.Api.Controllers;

[Authorize(Roles = "admin")]
[ApiController]
[Route("api/admin/settings")]
public sealed class AdminSettingsController : ControllerBase
{
    private readonly IApplicationSettingsService _settingsService;

    public AdminSettingsController(IApplicationSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public async Task<ActionResult<ApplicationSettings>> Get(CancellationToken cancellationToken)
    {
        return Ok(await _settingsService.GetAsync(cancellationToken));
    }

    [HttpPut]
    public async Task<ActionResult<ApplicationSettings>> Update([FromBody] UpdateApplicationSettingsRequest request, CancellationToken cancellationToken)
    {
        var result = await _settingsService.UpdateAsync(request, cancellationToken);
        return result.Status switch
        {
            ServiceResultStatus.Success => Ok(result.Value),
            ServiceResultStatus.BadRequest => BadRequest(new { result.Message }),
            _ => NotFound(new { result.Message })
        };
    }
}
