using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IAvailabilityService
{
    Task<IReadOnlyCollection<Availability>> ListFutureAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Availability>> ListFutureForMasseurAsync(string masseurId, CancellationToken cancellationToken);
    Task<ServiceResult<Availability>> CreateAsync(string masseurId, Availability entity, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(string id, Availability entity, string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(string id, string userId, string role, CancellationToken cancellationToken);
}
