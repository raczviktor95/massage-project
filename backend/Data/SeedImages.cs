namespace MassageProject.Api.Data;

public static class SeedImages
{
    private const string DataUrlPrefix = "data:image/png;base64,";

    private static readonly IReadOnlyDictionary<string, Lazy<string>> Images =
        new Dictionary<string, Lazy<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["article-relax.png"] = Create("article-relax.png"),
            ["article-sport.png"] = Create("article-sport.png"),
            ["massage-back.png"] = Create("massage-back.png"),
            ["massage-relax.png"] = Create("massage-relax.png"),
            ["massage-sport.png"] = Create("massage-sport.png"),
            ["masseur-profile.png"] = Create("masseur-profile.png")
        };

    public static string DataUrlFor(string fileName)
    {
        if (!Images.TryGetValue(fileName, out var image))
        {
            throw new ArgumentException($"Unknown seed image: {fileName}", nameof(fileName));
        }

        return image.Value;
    }

    private static Lazy<string> Create(string fileName) =>
        new(() =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "SeedAssets", fileName);
            var bytes = File.ReadAllBytes(path);
            return DataUrlPrefix + Convert.ToBase64String(bytes);
        });
}
