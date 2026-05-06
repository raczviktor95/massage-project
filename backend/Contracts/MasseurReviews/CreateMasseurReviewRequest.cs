using System.ComponentModel.DataAnnotations;

namespace MassageProject.Api.Contracts.MasseurReviews;

public sealed class CreateMasseurReviewRequest
{
    [Required]
    public string MasseurId { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(800)]
    public string? Comment { get; set; }
}
