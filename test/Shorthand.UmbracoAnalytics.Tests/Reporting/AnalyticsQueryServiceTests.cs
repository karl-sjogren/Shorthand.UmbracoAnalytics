using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Reporting;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Reporting;

public sealed class AnalyticsQueryServiceTests : IDisposable {
    private static readonly DateOnly _day1 = new(2026, 12, 7);
    private static readonly DateOnly _day2 = new(2026, 12, 8);
    private static readonly DateOnly _day3 = new(2026, 12, 9);
    private static readonly Guid _postKey = Guid.NewGuid();

    private readonly SqliteAnalyticsDbContextExecutor _database = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));
    private readonly UmbracoAnalyticsOptions _options = new();

    [Fact]
    public async Task GetSummaryAsync_SameVisitorOnSeveralDays_SumsDailyUniquesAsync() {
        // Arrange
        // Hashes rotate daily, so one person on two days shows up as two different hashes
        await AddSessionAsync(_day1, 1, ("/", null), ("/blog/", null));
        await AddSessionAsync(_day2, 2, ("/", null));
        await AddSessionAsync(_day2, 2, ("/about/", null));
        await AddSessionAsync(_day2, 3, ("/", null));

        // Act
        var result = await CreateService().GetSummaryAsync(new AnalyticsQuery(_day1, _day2), TestCancellationToken);

        // Assert
        result.Current.UniqueVisitors.ShouldBe(3);
        result.Current.Visits.ShouldBe(4);
        result.Current.Pageviews.ShouldBe(5);
    }

    [Fact]
    public async Task GetSummaryAsync_Sessions_CalculatesBounceRateAndAveragesAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, durationSeconds: 120, ("/", 10_000), ("/blog/", 30_000));
        await AddSessionAsync(_day1, 2, durationSeconds: 0, ("/", 0));

        // Act
        var result = await CreateService().GetSummaryAsync(new AnalyticsQuery(_day1, _day1), TestCancellationToken);

        // Assert
        result.Current.BounceRate.ShouldBe(0.5);
        result.Current.AverageVisitDurationSeconds.ShouldBe(60);

        // Page views without any engaged time are left out of the average
        result.Current.AverageTimeOnPageSeconds.ShouldBe(20);
    }

    [Fact]
    public async Task GetSummaryAsync_PreviousPeriod_ReturnsTotalsForPrecedingRangeAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/", null));
        await AddSessionAsync(_day2, 2, ("/", null));
        await AddSessionAsync(_day3, 3, ("/", null));
        await AddSessionAsync(_day3, 4, ("/", null));

        // Act
        var result = await CreateService().GetSummaryAsync(new AnalyticsQuery(_day3, _day3), TestCancellationToken);

        // Assert
        result.Current.UniqueVisitors.ShouldBe(2);
        result.Previous.UniqueVisitors.ShouldBe(1);
    }

    [Fact]
    public async Task GetSummaryAsync_NoData_ReturnsZeroesAsync() {
        // Act
        var result = await CreateService().GetSummaryAsync(new AnalyticsQuery(_day1, _day3), TestCancellationToken);

        // Assert
        result.Current.ShouldBe(new AnalyticsTotals(0, 0, 0, 0, 0, 0));
    }

    [Fact]
    public async Task GetSummaryAsync_ContentKey_OnlyCountsThatPageAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/", null), ("/blog/post/", _postKey));
        await AddSessionAsync(_day1, 2, ("/", null));
        await AddSessionAsync(_day1, 3, ("/blog/post/", _postKey));

        // Act
        var result = await CreateService().GetSummaryAsync(new AnalyticsQuery(_day1, _day1, _postKey), TestCancellationToken);

        // Assert
        result.Current.UniqueVisitors.ShouldBe(2);
        result.Current.Pageviews.ShouldBe(2);
        result.Current.Visits.ShouldBe(2);
    }

    [Fact]
    public async Task GetVisitorTotalsAsync_Data_ReturnsTodayWeekAndMonthAsync() {
        // Arrange
        // 2026-12-09 is a Wednesday, so the week started on Monday 2026-12-07
        await AddSessionAsync(new DateOnly(2026, 11, 30), 10, ("/", null));
        await AddSessionAsync(new DateOnly(2026, 12, 1), 11, ("/", null));
        await AddSessionAsync(new DateOnly(2026, 12, 6), 12, ("/", null));
        await AddSessionAsync(_day1, 1, ("/", null));
        await AddSessionAsync(_day3, 3, ("/", null));
        await AddSessionAsync(_day3, 4, ("/", null));

        // Act
        var result = await CreateService().GetVisitorTotalsAsync(null, TestCancellationToken);

        // Assert
        result.ShouldBe(new AnalyticsVisitorTotals(2, 3, 5));
    }

    [Fact]
    public async Task GetVisitorTotalsAsync_LocalTimeZone_UsesLocalDayAsync() {
        // Arrange
        _options.TimeZone = "Europe/Stockholm";
        _timeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 9, 23, 30, 0, TimeSpan.Zero));
        await AddSessionAsync(new DateOnly(2026, 12, 10), 1, ("/", null));

        // Act
        var result = await CreateService().GetVisitorTotalsAsync(null, TestCancellationToken);

        // Assert
        result.Today.ShouldBe(1);
    }

    [Fact]
    public async Task GetTimeseriesAsync_Daily_ReturnsOnePointPerDayIncludingEmptyDaysAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/", null), ("/blog/", null));
        await AddSessionAsync(_day3, 3, ("/", null));

        // Act
        var result = await CreateService().GetTimeseriesAsync(new AnalyticsQuery(_day1, _day3), AnalyticsInterval.Day, TestCancellationToken);

        // Assert
        result.ShouldBe([
            new AnalyticsTimeseriesPoint(new DateTime(2026, 12, 7), 1, 2),
            new AnalyticsTimeseriesPoint(new DateTime(2026, 12, 8), 0, 0),
            new AnalyticsTimeseriesPoint(new DateTime(2026, 12, 9), 1, 1)
        ]);
    }

    [Fact]
    public async Task GetTimeseriesAsync_Monthly_SumsDailyPointsPerMonthAsync() {
        // Arrange
        await AddSessionAsync(new DateOnly(2026, 11, 29), 1, ("/", null));
        await AddSessionAsync(new DateOnly(2026, 11, 30), 2, ("/", null));
        await AddSessionAsync(_day1, 3, ("/", null), ("/blog/", null));

        // Act
        var result = await CreateService().GetTimeseriesAsync(new AnalyticsQuery(new DateOnly(2026, 11, 1), _day3), AnalyticsInterval.Month, TestCancellationToken);

        // Assert
        result.ShouldBe([
            new AnalyticsTimeseriesPoint(new DateTime(2026, 11, 1), 2, 2),
            new AnalyticsTimeseriesPoint(new DateTime(2026, 12, 1), 1, 2)
        ]);
    }

    [Fact]
    public async Task GetTimeseriesAsync_Hourly_BucketsByLocalHourAsync() {
        // Arrange
        _options.TimeZone = "Europe/Stockholm";
        await AddSessionAsync(_day1, 1, new DateTimeOffset(2026, 12, 7, 8, 15, 0, TimeSpan.Zero), ("/", null), ("/blog/", null));
        await AddSessionAsync(_day1, 2, new DateTimeOffset(2026, 12, 7, 8, 45, 0, TimeSpan.Zero), ("/", null));

        // Act
        var result = await CreateService().GetTimeseriesAsync(new AnalyticsQuery(_day1, _day1), AnalyticsInterval.Hour, TestCancellationToken);

        // Assert
        result.Count.ShouldBe(24);
        result[9].ShouldBe(new AnalyticsTimeseriesPoint(new DateTime(2026, 12, 7, 9, 0, 0), 2, 3));
        result.Where((_, index) => index != 9).ShouldAllBe(x => x.Visitors == 0 && x.Pageviews == 0);
    }

    [Fact]
    public async Task GetTopPagesAsync_Pageviews_OrdersByVisitorsAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/", null), ("/blog/post/", _postKey), ("/", null));
        await AddSessionAsync(_day1, 2, ("/blog/post/", _postKey));
        await AddSessionAsync(_day1, 3, ("/blog/post/", _postKey));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.Count.ShouldBe(2);
        result[0].Path.ShouldBe("/blog/post/");
        result[0].ContentKey.ShouldBe(_postKey);
        result[0].Visitors.ShouldBe(3);
        result[0].Pageviews.ShouldBe(3);
        result[1].Path.ShouldBe("/");
        result[1].Visitors.ShouldBe(1);
        result[1].Pageviews.ShouldBe(2);
    }

    [Fact]
    public async Task GetTopPagesAsync_EngagedTime_ReturnsAverageTimeOnPageAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/blog/post/", 10_000));
        await AddSessionAsync(_day1, 2, ("/blog/post/", 50_000));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().AverageTimeOnPageSeconds.ShouldBe(30);
    }

    [Fact]
    public async Task GetTopPagesAsync_Limit_ReturnsAtMostLimitPagesAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/a/", null), ("/b/", null), ("/c/", null));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(2), TestCancellationToken);

        // Assert
        result.Count.ShouldBe(2);
    }

    [Fact]
    public async Task GetTopPagesAsync_Offset_SkipsHigherRankedPagesAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/a/", null), ("/b/", null), ("/c/", null));
        await AddSessionAsync(_day1, 2, ("/a/", null), ("/b/", null));
        await AddSessionAsync(_day1, 3, ("/a/", null));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(1, 1), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().Path.ShouldBe("/b/");
    }

    [Fact]
    public async Task GetTopPagesAsync_Search_ReturnsPagesContainingTextAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/blog/first/", null), ("/about/", null), ("/BLOG/second/", null));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10, Search: "blog"), TestCancellationToken);

        // Assert
        result.Select(x => x.Path).ShouldBe(["/BLOG/second/", "/blog/first/"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("[a]")]
    public async Task GetTopPagesAsync_SearchWithWildcard_MatchesLiterallyAsync(string search) {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/plain/", null), ($"/odd{search}/", null));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10, Search: search), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().Path.ShouldBe($"/odd{search}/");
    }

    [Fact]
    public async Task GetTopPagesAsync_ErrorStatusCodes_LeavesOutErrorPagesAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/", 200), ("/missing/", 404), ("/broken/", 500), ("/old/", null));

        // Act
        var result = await CreateService().GetTopPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.Select(x => x.Path).ShouldBe(["/", "/old/"]);
    }

    [Fact]
    public async Task GetStatusCodesAsync_Pageviews_GroupsByStatusCodeIncludingUnknownAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/", 200), ("/missing/", 404), ("/about/", 200));
        await AddSessionWithStatusCodesAsync(_day1, 2, ("/", 200), ("/old/", null));
        await AddSessionWithStatusCodesAsync(_day1, 3, ("/gone/", 404));

        // Act
        var result = await CreateService().GetStatusCodesAsync(new AnalyticsQuery(_day1, _day1), TestCancellationToken);

        // Assert
        result.ShouldBe([
            new AnalyticsStatusCodeItem(200, 2, 3),
            new AnalyticsStatusCodeItem(404, 2, 2),
            new AnalyticsStatusCodeItem(null, 1, 1)
        ]);
    }

    [Fact]
    public async Task GetStatusCodesAsync_ContentKey_OnlyCountsThatPageAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/", 200), ("/missing/", 404));

        // Act
        var result = await CreateService().GetStatusCodesAsync(new AnalyticsQuery(_day1, _day1, _postKey), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().StatusCode.ShouldBe(404);
    }

    [Fact]
    public async Task GetErrorPagesAsync_Pageviews_ReturnsErrorPathsOrderedByPageviewsAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/", 200), ("/missing/", 404), ("/broken/", 500), ("/missing/", 404));
        await AddSessionWithStatusCodesAsync(_day1, 2, ("/missing/", 404), ("/old/", null));

        // Act
        var result = await CreateService().GetErrorPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.ShouldBe([
            new AnalyticsErrorPage("/missing/", 404, 2, 3),
            new AnalyticsErrorPage("/broken/", 500, 1, 1)
        ]);
    }

    [Fact]
    public async Task GetErrorPagesAsync_SamePathWithDifferentStatusCodes_ListsEachStatusCodeAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/flaky/", 500));
        await AddSessionWithStatusCodesAsync(_day1, 2, ("/flaky/", 503));

        // Act
        var result = await CreateService().GetErrorPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.Select(x => x.StatusCode).ShouldBe([500, 503]);
    }

    [Fact]
    public async Task GetErrorPagesAsync_SearchAndOffset_ReturnsMatchingPageAsync() {
        // Arrange
        await AddSessionWithStatusCodesAsync(_day1, 1, ("/blog/a/", 404), ("/blog/b/", 404), ("/shop/", 404));
        await AddSessionWithStatusCodesAsync(_day1, 2, ("/blog/a/", 404));

        // Act
        var result = await CreateService().GetErrorPagesAsync(new AnalyticsQuery(_day1, _day1), new AnalyticsListRequest(10, 1, "blog"), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().Path.ShouldBe("/blog/b/");
    }

    [Fact]
    public async Task GetBreakdownAsync_Source_GroupsSessionsIncludingDirectAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, referrerSource: "google.com");
        await AddSessionAsync(_day1, 1, referrerSource: "google.com");
        await AddSessionAsync(_day1, 2, referrerSource: "google.com");
        await AddSessionAsync(_day1, 3, referrerSource: null);

        // Act
        var result = await CreateService().GetBreakdownAsync(new AnalyticsQuery(_day1, _day1), AnalyticsDimension.Source, new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.ShouldBe([
            new AnalyticsBreakdownItem("google.com", 2, 3),
            new AnalyticsBreakdownItem(null, 1, 1)
        ]);
    }

    [Fact]
    public async Task GetBreakdownAsync_Search_ReturnsMatchingValuesWithoutDirectAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, referrerSource: "google.com");
        await AddSessionAsync(_day1, 2, referrerSource: "news.google.com");
        await AddSessionAsync(_day1, 3, referrerSource: "bing.com");
        await AddSessionAsync(_day1, 4, referrerSource: null);

        // Act
        var result = await CreateService().GetBreakdownAsync(new AnalyticsQuery(_day1, _day1), AnalyticsDimension.Source, new AnalyticsListRequest(10, Search: "Google"), TestCancellationToken);

        // Assert
        result.Select(x => x.Value).ShouldBe(["google.com", "news.google.com"]);
    }

    [Fact]
    public async Task GetBreakdownAsync_Offset_ReturnsNextPageInStableOrderAsync() {
        // Arrange
        await AddSessionAsync(_day1, 1, referrerSource: "c.com");
        await AddSessionAsync(_day1, 2, referrerSource: "a.com");
        await AddSessionAsync(_day1, 3, referrerSource: "b.com");

        // Act
        var result = await CreateService().GetBreakdownAsync(new AnalyticsQuery(_day1, _day1), AnalyticsDimension.Source, new AnalyticsListRequest(2, 1), TestCancellationToken);

        // Assert
        result.Select(x => x.Value).ShouldBe(["b.com", "c.com"]);
    }

    [Theory]
    [InlineData(AnalyticsDimension.Country, "SE")]
    [InlineData(AnalyticsDimension.Device, "Mobile")]
    [InlineData(AnalyticsDimension.Browser, "Firefox")]
    [InlineData(AnalyticsDimension.OperatingSystem, "Android")]
    [InlineData(AnalyticsDimension.EntryPage, "/entry/")]
    [InlineData(AnalyticsDimension.ExitPage, "/exit/")]
    public async Task GetBreakdownAsync_Dimension_GroupsByThatDimensionAsync(AnalyticsDimension dimension, string expected) {
        // Arrange
        await AddSessionAsync(_day1, 1, ("/entry/", null), ("/exit/", null));

        // Act
        var result = await CreateService().GetBreakdownAsync(new AnalyticsQuery(_day1, _day1), dimension, new AnalyticsListRequest(10), TestCancellationToken);

        // Assert
        result.ShouldHaveSingleItem().Value.ShouldBe(expected);
    }

    [Fact]
    public async Task GetCurrentVisitorsAsync_RecentSessions_CountsDistinctVisitorsAsync() {
        // Arrange
        var now = _timeProvider.GetUtcNow();
        await AddSessionAsync(_day3, 1, now.AddMinutes(-2), ("/", null));
        await AddSessionAsync(_day3, 1, now.AddMinutes(-1), ("/", null));
        await AddSessionAsync(_day3, 2, now.AddMinutes(-4), ("/", null));
        await AddSessionAsync(_day3, 3, now.AddMinutes(-6), ("/", null));

        // Act
        var result = await CreateService().GetCurrentVisitorsAsync(TestCancellationToken);

        // Assert
        result.ShouldBe(2);
    }

    public void Dispose() =>
        _database.Dispose();

    private AnalyticsQueryService CreateService() =>
        new(_database, Options.Create(_options), _timeProvider);

    private Task AddSessionAsync(DateOnly day, long visitorHash, params (string Path, object? ContentKeyOrEngagement)[] pageviews) =>
        AddSessionAsync(day, visitorHash, Noon(day), 0, null, pageviews);

    private Task AddSessionAsync(DateOnly day, long visitorHash, int durationSeconds, params (string Path, object? ContentKeyOrEngagement)[] pageviews) =>
        AddSessionAsync(day, visitorHash, Noon(day), durationSeconds, null, pageviews);

    private Task AddSessionAsync(DateOnly day, long visitorHash, DateTimeOffset startedAt, params (string Path, object? ContentKeyOrEngagement)[] pageviews) =>
        AddSessionAsync(day, visitorHash, startedAt, 0, null, pageviews);

    private Task AddSessionAsync(DateOnly day, long visitorHash, string? referrerSource) =>
        AddSessionAsync(day, visitorHash, Noon(day), 0, referrerSource, [("/", null)]);

    // Error pages are attributed to the Umbraco 404 page, so those page views get the post key as their content key
    private async Task AddSessionWithStatusCodesAsync(DateOnly day, long visitorHash, params (string Path, int? StatusCode)[] pageviews) {
        var startedAt = Noon(day);
        var session = new AnalyticsSession {
            VisitorHash = visitorHash,
            Day = day,
            StartedAt = startedAt,
            LastSeenAt = startedAt,
            EntryPath = pageviews[0].Path,
            ExitPath = pageviews[^1].Path,
            PageviewCount = pageviews.Length,
            Device = "Desktop",
            Browser = "Firefox",
            OperatingSystem = "Linux",
            Pageviews = pageviews
                .Select(pageview => new AnalyticsPageview {
                    VisitorHash = visitorHash,
                    Day = day,
                    Timestamp = startedAt,
                    Path = pageview.Path,
                    ContentKey = pageview.StatusCode == 404 ? _postKey : null,
                    StatusCode = pageview.StatusCode
                })
                .ToList()
        };

        await using var context = _database.CreateContext();
        context.Sessions.Add(session);
        await context.SaveChangesAsync(TestCancellationToken);
    }

    private static DateTimeOffset Noon(DateOnly day) =>
        new(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    // The second tuple item is a content key when it is a Guid and engaged milliseconds when it is an int
    private async Task AddSessionAsync(
            DateOnly day,
            long visitorHash,
            DateTimeOffset startedAt,
            int durationSeconds,
            string? referrerSource,
            (string Path, object? ContentKeyOrEngagement)[] pageviews) {
        var session = new AnalyticsSession {
            VisitorHash = visitorHash,
            Day = day,
            StartedAt = startedAt,
            LastSeenAt = startedAt.AddSeconds(durationSeconds),
            DurationSeconds = durationSeconds,
            EntryPath = pageviews[0].Path,
            ExitPath = pageviews[^1].Path,
            PageviewCount = pageviews.Length,
            ReferrerSource = referrerSource,
            Country = "SE",
            Device = "Mobile",
            Browser = "Firefox",
            OperatingSystem = "Android",
            Pageviews = pageviews
                .Select(pageview => new AnalyticsPageview {
                    VisitorHash = visitorHash,
                    Day = day,
                    Timestamp = startedAt,
                    Path = pageview.Path,
                    ContentKey = pageview.ContentKeyOrEngagement as Guid?,
                    EngagedMilliseconds = pageview.ContentKeyOrEngagement as int? ?? 0
                })
                .ToList()
        };

        await using var context = _database.CreateContext();
        context.Sessions.Add(session);
        await context.SaveChangesAsync(TestCancellationToken);
    }
}
