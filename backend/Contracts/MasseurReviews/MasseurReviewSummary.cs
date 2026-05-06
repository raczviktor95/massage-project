namespace MassageProject.Api.Contracts.MasseurReviews;

public sealed class MasseurReviewSummary
{
    public string MasseurId { get; set; } = string.Empty;

    public double AverageRating { get; set; }

    public int ReviewCount { get; set; }

    public List<MasseurReviewItem> Reviews { get; set; } = [];
}
