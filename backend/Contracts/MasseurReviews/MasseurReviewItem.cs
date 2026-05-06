namespace MassageProject.Api.Contracts.MasseurReviews;

public sealed class MasseurReviewItem
{
    public string? Id { get; set; }

    public string MasseurId { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }
}
