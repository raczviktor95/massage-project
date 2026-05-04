using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.Admin;

public sealed class UpdateApplicationSettingsRequest
{
    [Range(0, 720)]
    public int AvailabilityMinAdvanceHours { get; set; }

    [Range(1, 730)]
    public int AvailabilityMaxAdvanceDays { get; set; }

    [Range(0, 720)]
    public int AvailabilityCancellationDeadlineHours { get; set; }
}
