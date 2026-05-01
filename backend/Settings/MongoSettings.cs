namespace MassageProject.Api.Settings;

public sealed class MongoSettings
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; init; } = "mongodb://localhost:27017";
    public string DatabaseName { get; init; } = "massage_project";
}
