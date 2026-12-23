namespace Shorthand.UmbracoAnalytics.Seeder;

/// <summary>
/// A made-up blog, used when the database has little or no Umbraco content.
/// </summary>
internal static class GeneratedPages {
    private const int _tagCount = 12;
    private const int _postCount = 150;

    private static readonly string[] _staticPaths = ["/", "/blog/", "/about/", "/projects/", "/contact/", "/search/"];

    private static readonly string[] _words = [
        "umbraco", "dotnet", "azure", "docker", "sql", "performance", "caching", "testing", "razor", "blazor",
        "vite", "typescript", "lit", "css", "accessibility", "privacy", "analytics", "search", "examine", "lucene",
        "migrations", "hosting", "logging", "security", "headless", "delivery", "api", "images", "media", "forms",
        "deploy", "pipelines", "github", "actions", "release", "upgrade", "notes", "tips", "guide", "debugging"
    ];

    public static IReadOnlyList<SeedPage> Create(Random random) {
        var paths = new List<string>(_staticPaths);

        paths.AddRange(random
            .GetItems(_words, _tagCount * 2)
            .Distinct(StringComparer.Ordinal)
            .Take(_tagCount)
            .Select(tag => $"/tags/{tag}/"));

        var posts = new HashSet<string>(StringComparer.Ordinal);
        while(posts.Count < _postCount) {
            var year = random.Next(2019, 2027);
            var slug = string.Join('-', random.GetItems(_words, random.Next(2, 5)));
            posts.Add($"/blog/{year}/{slug}/");
        }

        paths.AddRange(posts);

        return paths
            .Select(path => new SeedPage(path, CreateKey(random)))
            .ToList();
    }

    private static Guid CreateKey(Random random) {
        Span<byte> bytes = stackalloc byte[16];
        random.NextBytes(bytes);

        return new Guid(bytes);
    }
}
