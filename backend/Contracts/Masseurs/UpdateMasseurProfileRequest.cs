namespace MassageProject.Api.Contracts.Masseurs;

public sealed class UpdateMasseurProfileRequest
{
    public string? Description { get; set; }

    public string? ImageUrl { get; set; }
}
