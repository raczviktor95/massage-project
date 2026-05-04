using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Appointments;

public sealed class CreateAppointmentRequest
{
    [Required]
    public string MasseurId { get; set; } = string.Empty;

    [Required]
    public string MassageTypeId { get; set; } = string.Empty;

    [Required]
    public DateTime StartTime { get; set; }
}
