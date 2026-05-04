using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IApplicationSettingsService
{
    Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken);
    Task<ServiceResult<ApplicationSettings>> UpdateAsync(UpdateApplicationSettingsRequest request, CancellationToken cancellationToken);
}
