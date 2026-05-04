using MassageProject.Api.Contracts.Admin;
using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IAdminMasseurService
{
    Task<ServiceResult<Masseur>> CreateAsync(AdminMasseurRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(string id, AdminMasseurRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken);
}
