using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Appointments;

public sealed class MoveAppointmentRequest
{
    [Required]
    public DateTime StartTime { get; set; }
}
