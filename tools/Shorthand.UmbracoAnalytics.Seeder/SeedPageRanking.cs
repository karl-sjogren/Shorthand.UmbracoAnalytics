namespace Shorthand.UmbracoAnalytics.Seeder;

internal static class SeedPageRanking {
    // Below this many documents the overview looks empty
    private const int _minimumUmbracoPageCount = 20;

    /// <summary>
    /// Puts the pages in order of popularity. A site with few documents is filled up with made-up pages, which rank
    /// below the real ones so every document gets a fair share of the traffic.
    /// </summary>
    public static IReadOnlyList<SeedPage> Create(IReadOnlyList<SeedPage> umbracoPages, Random random) {
        var pages = Shuffle(umbracoPages, random);

        if(umbracoPages.Count >= _minimumUmbracoPageCount) {
            return pages;
        }

        var umbracoPaths = umbracoPages
            .Select(page => page.Path)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var generatedPages = Shuffle(GeneratedPages.Create(random), random)
            .Where(page => !umbracoPaths.Contains(page.Path));

        return [.. pages, .. generatedPages];
    }

    // The first page is the start page, which stays the most popular
    private static SeedPage[] Shuffle(IReadOnlyList<SeedPage> pages, Random random) {
        var shuffled = pages.ToArray();
        if(shuffled.Length > 1) {
            random.Shuffle(shuffled.AsSpan(1));
        }

        return shuffled;
    }
}
