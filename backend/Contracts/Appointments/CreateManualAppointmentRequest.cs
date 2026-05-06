using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Appointments;

public sealed class CreateManualAppointmentRequest
{
    public string? CustomerUserId { get; set; }

    public string? CustomerName { get; set; }

    public string? CustomerPhone { get; set; }

    [Required]
    public string MassageTypeId { get; set; } = string.Empty;

    [Required]
    public DateTime StartTime { get; set; }
}
