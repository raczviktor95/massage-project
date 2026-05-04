namespace MassageProject.Api.Contracts.Masseurs;

public sealed class UpdateMasseurMassageTypesRequest
{
    public List<string> MassageTypeIds { get; set; } = [];
}
