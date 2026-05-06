using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;

namespace MassageProject.Api.Models;

[BsonCollection("masseurreviews")]
public sealed class MasseurReview : MongoDocument
{
    [Required]
    public string MasseurId { get; set; } = string.Empty;

    [Required]
    public string CustomerId { get; set; } = string.Empty;

    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    public string? Comment { get; set; }
}
