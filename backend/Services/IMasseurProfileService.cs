using MassageProject.Api.Contracts.Masseurs;
using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IMasseurProfileService
{
    Task<ServiceResult<Masseur>> GetCurrentProfileAsync(string userId, string? email, string? username, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateCurrentProfileAsync(string userId, string? email, string? username, UpdateMasseurProfileRequest? request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateCurrentProfileDescriptionAsync(string userId, string? email, string? username, UpdateMasseurDescriptionRequest? request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateCurrentMassageTypesAsync(string userId, string? email, string? username, UpdateMasseurMassageTypesRequest? request, CancellationToken cancellationToken);
}
