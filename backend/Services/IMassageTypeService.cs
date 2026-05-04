using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IMassageTypeService
{
    Task<IReadOnlyCollection<MassageType>> ListPublicAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<MassageType>> ListAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<MassageType>> ListForMasseurAsync(string masseurId, CancellationToken cancellationToken);
    Task<ServiceResult<MassageType>> CreateAsync(MassageType entity, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(string id, MassageType entity, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken);
}
