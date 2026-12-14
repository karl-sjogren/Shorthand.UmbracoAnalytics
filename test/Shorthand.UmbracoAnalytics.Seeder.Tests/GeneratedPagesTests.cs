namespace Shorthand.UmbracoAnalytics.Seeder.Tests;

public class GeneratedPagesTests {
    [Fact]
    public void Create_AnySeed_ReturnsUniquePathsStartingWithTheStartPage() {
        // Act
        var pages = GeneratedPages.Create(new Random(7));

        // Assert
        pages[0].Path.ShouldBe("/");
        pages.Select(x => x.Path).ShouldBeUnique();
        pages.Select(x => x.ContentKey).ShouldBeUnique();
        pages.ShouldAllBe(page => page.Path.StartsWith('/') && page.Path.EndsWith('/'));
    }
}
