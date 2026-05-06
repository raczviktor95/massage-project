using MassageProject.Api.Contracts.Appointments;
using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public interface IAppointmentService
{
    Task<ServiceResult<List<AppointmentListItem>>> ListAsync(string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult<Appointment>> GetByIdAsync(string id, string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult<Appointment>> CreateAsync(string customerId, CreateAppointmentRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<Appointment>> CreateByMasseurAsync(string masseurId, CreateManualAppointmentRequest request, CancellationToken cancellationToken);
    Task<ServiceResult> UpdateAsync(string id, Appointment entity, string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult> ChangeStatusAsync(string id, string status, string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult> MoveAsync(string id, MoveAppointmentRequest request, string userId, string role, CancellationToken cancellationToken);
    Task<ServiceResult> DeleteAsync(string id, string userId, string role, CancellationToken cancellationToken);
}
