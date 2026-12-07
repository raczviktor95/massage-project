using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Settings;

public sealed class AppointmentExpirySettings
{
    public const string SectionName = "AppointmentExpiry";

    [Range(1, 3600)]
    public int IntervalSeconds { get; set; } = 60;

    [Range(1, 500)]
    public int BatchSize { get; set; } = 100;
}
