using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("appointment")]
public sealed class Appointment : MongoDocument
{
    [Required]
    public string CustomerId { get; set; } = string.Empty;

    [Required]
    public string MasseurId { get; set; } = string.Empty;

    [Required]
    public string MassageTypeId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    [Required]
    public string Status { get; set; } = "pending";

    public string? Notes { get; set; }
}
