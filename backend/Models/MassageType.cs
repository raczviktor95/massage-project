using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("massagetypes")]
public sealed class MassageType : MongoDocument
{
    public string MasseurId { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    [Range(1, 480)]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "999999")]
    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Price { get; set; }

    public bool Active { get; set; } = true;
}
