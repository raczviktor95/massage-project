using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("availability")]
public sealed class Availability : MongoDocument
{
    [Required]
    public string MasseurId { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string? Notes { get; set; }
}
