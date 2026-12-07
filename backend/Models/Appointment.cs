using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("appointment")]
public sealed class Appointment : MongoDocument
{
    public string CustomerId { get; set; } = string.Empty;

    public string? GuestName { get; set; }

    public string? GuestPhone { get; set; }

    [Required]
    public string MasseurId { get; set; } = string.Empty;

    [Required]
    public string MassageTypeId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    [Required]
    public string Status { get; set; } = "pending";

    public DateTime? ExpiresAtUtc { get; set; }

    // Internal recovery marker; clients must not control the expiry workflow.
    [System.Text.Json.Serialization.JsonIgnore]
    [BsonIgnoreIfDefault]
    public bool ExpiryReleasePending { get; set; }

    public string? Notes { get; set; }
}
