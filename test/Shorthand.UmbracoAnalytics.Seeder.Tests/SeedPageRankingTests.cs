namespace Shorthand.UmbracoAnalytics.Seeder.Tests;

public class SeedPageRankingTests {
    [Fact]
    public void Create_FewUmbracoPages_RanksThemAboveGeneratedPages() {
        // Arrange
        var umbracoPages = CreateUmbracoPages(3);

        // Act
        var pages = SeedPageRanking.Create(umbracoPages, new Random(7));

        // Assert
        pages.Count.ShouldBeGreaterThan(100);
        pages[0].ShouldBe(umbracoPages[0]);
        pages.Take(3).ShouldBe(umbracoPages, ignoreOrder: true);
    }

    [Fact]
    public void Create_UmbracoPageWithGeneratedPath_KeepsOnlyTheUmbracoPage() {
        // Arrange
        var blogPage = new SeedPage("/blog/", Guid.NewGuid());
        var umbracoPages = new List<SeedPage> { new("/", Guid.NewGuid()), blogPage };

        // Act
        var pages = SeedPageRanking.Create(umbracoPages, new Random(7));

        // Assert
        pages.Select(x => x.Path).ShouldBeUnique();
        pages.ShouldContain(blogPage);
    }

    [Theory]
    [InlineData(19, true)]
    [InlineData(20, false)]
    public void Create_AroundTheLimit_OnlyFillsUpSmallSites(int umbracoPageCount, bool shouldFillUp) {
        // Arrange
        var umbracoPages = CreateUmbracoPages(umbracoPageCount);

        // Act
        var pages = SeedPageRanking.Create(umbracoPages, new Random(7));

        // Assert
        (pages.Count > umbracoPageCount).ShouldBe(shouldFillUp);
    }

    [Fact]
    public void Create_NoUmbracoPages_ReturnsGeneratedPagesStartingWithTheStartPage() {
        // Act
        var pages = SeedPageRanking.Create([], new Random(7));

        // Assert
        pages.Count.ShouldBeGreaterThan(100);
        pages[0].Path.ShouldBe("/");
    }

    private static List<SeedPage> CreateUmbracoPages(int count) =>
        Enumerable
            .Range(0, count)
            .Select(index => new SeedPage(index == 0 ? "/" : $"/page-{index}/", Guid.NewGuid()))
            .ToList();
}
