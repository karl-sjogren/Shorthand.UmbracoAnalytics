namespace Shorthand.UmbracoAnalytics.Seeder.Tests;

public class AnalyticsDataGeneratorTests {
    private static readonly DateOnly _today = new(2026, 12, 14);
    private static readonly DateTimeOffset _endOfToday = new(2026, 12, 14, 23, 59, 59, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(10_000, 60)]
    [InlineData(50_000, 90)]
    public void DistributePageviews_AnyTotal_SumsToTotal(int total, int days) {
        // Arrange
        var generator = CreateGenerator();

        // Act
        var targets = generator.DistributePageviews(total, _today.AddDays(-(days - 1)), days, _endOfToday);

        // Assert
        targets.Count.ShouldBe(days);
        targets.Sum().ShouldBe(total);
        targets.ShouldAllBe(target => target >= 0);
    }

    [Fact]
    public void DistributePageviews_AtMidnight_GivesTodayNoPageviews() {
        // Arrange
        var generator = CreateGenerator();
        var midnight = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

        // Act
        var targets = generator.DistributePageviews(10_000, _today.AddDays(-29), 30, midnight);

        // Assert
        targets[^1].ShouldBe(0);
        targets.Sum().ShouldBe(10_000);
    }

    [Fact]
    public void GenerateDay_PastDay_ReturnsTargetPageviews() {
        // Arrange
        var generator = CreateGenerator();

        // Act
        var sessions = generator.GenerateDay(_today.AddDays(-1), 500, _endOfToday);

        // Assert
        sessions.Sum(x => x.PageviewCount).ShouldBe(500);
        sessions.Sum(x => x.Pageviews.Count).ShouldBe(500);
    }

    [Fact]
    public void GenerateDay_PastDay_ReturnsMostlySuccessfulPageviewsWithSomeErrors() {
        // Arrange
        var generator = CreateGenerator();

        // Act
        var pageviews = generator
            .GenerateDay(_today.AddDays(-1), 5_000, _endOfToday)
            .SelectMany(x => x.Pageviews)
            .ToList();

        // Assert
        pageviews.ShouldAllBe(pageview => pageview.StatusCode == 200 || pageview.StatusCode == 404 || pageview.StatusCode == 500);
        pageviews.Count(x => x.StatusCode == 200).ShouldBeGreaterThan(pageviews.Count * 9 / 10);
        pageviews.ShouldContain(x => x.StatusCode == 404);
        pageviews.Where(x => x.StatusCode == 404).ShouldAllBe(pageview => pageview.ContentKey == null);
    }

    [Fact]
    public void GenerateDay_PastDay_ReturnsConsistentSessions() {
        // Arrange
        var generator = CreateGenerator();
        var day = _today.AddDays(-1);

        // Act
        var sessions = generator.GenerateDay(day, 1_000, _endOfToday);

        // Assert
        foreach(var session in sessions) {
            var pageviews = session.Pageviews.ToList();

            session.Day.ShouldBe(day);
            session.PageviewCount.ShouldBe(pageviews.Count);
            session.EntryPath.ShouldBe(pageviews[0].Path);
            session.ExitPath.ShouldBe(pageviews[^1].Path);
            session.StartedAt.ShouldBe(pageviews[0].Timestamp);
            session.LastSeenAt.ShouldBeGreaterThanOrEqualTo(pageviews[^1].Timestamp);
            session.DurationSeconds.ShouldBe((int)(session.LastSeenAt - session.StartedAt).TotalSeconds);
            pageviews.ShouldAllBe(pageview => pageview.VisitorHash == session.VisitorHash);

            for(var index = 1; index < pageviews.Count; index++) {
                pageviews[index].Timestamp.ShouldBeGreaterThan(pageviews[index - 1].Timestamp);
                pageviews[index].Path.ShouldNotBe(pageviews[index - 1].Path);
            }
        }
    }

    [Fact]
    public void GenerateDay_Today_GeneratesNothingAfterNow() {
        // Arrange
        var generator = CreateGenerator();
        var now = new DateTimeOffset(2026, 12, 14, 9, 30, 0, TimeSpan.Zero);

        // Act
        var sessions = generator.GenerateDay(_today, 300, now);

        // Assert
        sessions.ShouldNotBeEmpty();
        sessions.ShouldAllBe(session => session.LastSeenAt <= now);
        sessions.SelectMany(x => x.Pageviews).ShouldAllBe(pageview => pageview.Timestamp <= now);
    }

    [Fact]
    public void GenerateDay_SinglePage_DoesNotLoopForever() {
        // Arrange
        var generator = new AnalyticsDataGenerator(new Random(1), [new SeedPage("/", null)], TimeZoneInfo.Utc);

        // Act
        var sessions = generator.GenerateDay(_today.AddDays(-1), 100, _endOfToday);

        // Assert
        sessions.Sum(x => x.PageviewCount).ShouldBe(100);
    }

    private static AnalyticsDataGenerator CreateGenerator() {
        var random = new Random(42);

        return new AnalyticsDataGenerator(random, GeneratedPages.Create(random), TimeZoneInfo.Utc);
    }
}
