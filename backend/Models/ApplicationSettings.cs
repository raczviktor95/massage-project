using MassageProject.Api.Data;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("applicationsettings")]
public sealed class ApplicationSettings : MongoDocument
{
    public int AvailabilityMinAdvanceHours { get; set; } = 24;

    public int AvailabilityMaxAdvanceDays { get; set; } = 90;

    public int AvailabilityCancellationDeadlineHours { get; set; } = 24;
}
