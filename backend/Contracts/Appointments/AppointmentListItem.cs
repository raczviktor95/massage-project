namespace MassageProject.Api.Contracts.Appointments;

public sealed class AppointmentListItem
{
    public string? Id { get; set; }

    public string CustomerId { get; set; } = string.Empty;

    public string MasseurId { get; set; } = string.Empty;

    public string MassageTypeId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string Status { get; set; } = "pending";

    public DateTime? ExpiresAtUtc { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public int CustomerNoShowCount { get; set; }
}
