using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;

namespace MassageProject.Api.Models;

[BsonCollection("articles")]
public sealed class Article : MongoDocument
{
    [Required]
    public string Title { get; set; } = string.Empty;

    public string? Summary { get; set; }

    [Required]
    public string HtmlContent { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public bool Active { get; set; } = true;

    public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;
}
