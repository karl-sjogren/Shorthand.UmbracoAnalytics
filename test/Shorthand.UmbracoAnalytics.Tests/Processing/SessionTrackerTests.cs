using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Processing;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Processing;

public sealed class SessionTrackerTests : IDisposable {
    private static readonly DateTimeOffset _start = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly _day = new(2026, 12, 13);

    private readonly SqliteAnalyticsDbContextExecutor _database = new();
    private readonly SessionTracker _tracker = new(Options.Create(new UmbracoAnalyticsOptions()));

    [Fact]
    public async Task ProcessAsync_FirstPageview_CreatesSessionAndPageviewAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        var pageview = CreatePageview(1, "/", _start) with {
            ContentKey = contentKey,
            StatusCode = 404,
            ReferrerSource = "google.com",
            Country = "SE",
            Device = "Mobile",
            Browser = "Safari",
            OperatingSystem = "iOS"
        };

        // Act
        await ProcessAsync(pageview);

        // Assert
        var session = await GetSingleSessionAsync();
        session.VisitorHash.ShouldBe(1);
        session.Day.ShouldBe(_day);
        session.StartedAt.ShouldBe(_start);
        session.LastSeenAt.ShouldBe(_start);
        session.EntryPath.ShouldBe("/");
        session.ExitPath.ShouldBe("/");
        session.PageviewCount.ShouldBe(1);
        session.ReferrerSource.ShouldBe("google.com");
        session.Country.ShouldBe("SE");
        session.Device.ShouldBe("Mobile");
        session.Browser.ShouldBe("Safari");
        session.OperatingSystem.ShouldBe("iOS");

        var storedPageview = session.Pageviews.ShouldHaveSingleItem();
        storedPageview.Path.ShouldBe("/");
        storedPageview.ContentKey.ShouldBe(contentKey);
        storedPageview.StatusCode.ShouldBe(404);
        storedPageview.VisitorHash.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_PageviewWithinTimeout_ContinuesSessionAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));

        // Act
        await ProcessAsync(CreatePageview(1, "/blog/", _start.AddMinutes(10)));

        // Assert
        var session = await GetSingleSessionAsync();
        session.PageviewCount.ShouldBe(2);
        session.EntryPath.ShouldBe("/");
        session.ExitPath.ShouldBe("/blog/");
        session.LastSeenAt.ShouldBe(_start.AddMinutes(10));
        session.Pageviews.Select(x => x.Path).ShouldBe(["/", "/blog/"], ignoreOrder: true);
    }

    [Fact]
    public async Task ProcessAsync_PageviewAfterTimeout_StartsNewSessionAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));

        // Act
        await ProcessAsync(CreatePageview(1, "/blog/", _start.AddMinutes(31)));

        // Assert
        await using var context = _database.CreateContext();
        var sessions = await context.Sessions.AsNoTracking().ToListAsync(TestCancellationToken);
        sessions.Count.ShouldBe(2);
        sessions.ShouldAllBe(x => x.PageviewCount == 1);
    }

    [Fact]
    public async Task ProcessAsync_DifferentVisitor_StartsNewSessionAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));

        // Act
        await ProcessAsync(CreatePageview(2, "/", _start.AddMinutes(1)));

        // Assert
        await using var context = _database.CreateContext();
        (await context.Sessions.CountAsync(TestCancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task ProcessAsync_RefreshOfSamePage_DoesNotAddPageviewAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start));

        // Act
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start.AddSeconds(5)));
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start.AddSeconds(10)));

        // Assert
        var session = await GetSingleSessionAsync();
        session.PageviewCount.ShouldBe(1);
        session.Pageviews.ShouldHaveSingleItem();
        session.LastSeenAt.ShouldBe(_start.AddSeconds(10));
    }

    [Fact]
    public async Task ProcessAsync_ReturningToEarlierPage_CountsNewPageviewAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));
        await ProcessAsync(CreatePageview(1, "/blog/", _start.AddMinutes(1)));

        // Act
        await ProcessAsync(CreatePageview(1, "/", _start.AddMinutes(2)));

        // Assert
        var session = await GetSingleSessionAsync();
        session.PageviewCount.ShouldBe(3);
        session.ExitPath.ShouldBe("/");
    }

    [Fact]
    public async Task ProcessAsync_PageviewAfterMidnightWithPreviousDayHash_ContinuesSessionAsync() {
        // Arrange
        var beforeMidnight = new DateTimeOffset(2026, 12, 13, 23, 55, 0, TimeSpan.Zero);
        await ProcessAsync(CreatePageview(1, "/", beforeMidnight));

        var afterMidnight = CreatePageview(2, "/blog/", beforeMidnight.AddMinutes(10)) with {
            Day = new DateOnly(2026, 12, 14),
            PreviousDayVisitorHash = 1
        };

        // Act
        await ProcessAsync(afterMidnight);

        // Assert
        var session = await GetSingleSessionAsync();
        session.VisitorHash.ShouldBe(2);
        session.Day.ShouldBe(_day);
        session.PageviewCount.ShouldBe(2);
        session.Pageviews.Single(x => x.Path == "/blog/").Day.ShouldBe(new DateOnly(2026, 12, 14));
    }

    [Fact]
    public async Task ProcessAsync_Engagement_AddsTimeToLatestPageviewForPathAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start));
        await ProcessAsync(CreatePageview(1, "/about/", _start.AddMinutes(1)));

        // Act
        await ProcessAsync(CreateEngagement(1, "/blog/post/", _start.AddMinutes(2), 4000));
        await ProcessAsync(CreateEngagement(1, "/blog/post/", _start.AddMinutes(3), 2500));

        // Assert
        var session = await GetSingleSessionAsync();
        session.Pageviews.Single(x => x.Path == "/blog/post/").EngagedMilliseconds.ShouldBe(6500);
        session.Pageviews.Single(x => x.Path == "/about/").EngagedMilliseconds.ShouldBe(0);
        session.LastSeenAt.ShouldBe(_start.AddMinutes(3));
    }

    [Fact]
    public async Task ProcessAsync_EngagementAfterRefresh_AddsToSamePageviewAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start));
        await ProcessAsync(CreateEngagement(1, "/blog/post/", _start.AddSeconds(30), 30000));
        await ProcessAsync(CreatePageview(1, "/blog/post/", _start.AddSeconds(31)));

        // Act
        await ProcessAsync(CreateEngagement(1, "/blog/post/", _start.AddSeconds(90), 59000));

        // Assert
        var session = await GetSingleSessionAsync();
        session.Pageviews.ShouldHaveSingleItem().EngagedMilliseconds.ShouldBe(89000);
    }

    [Fact]
    public async Task ProcessAsync_EngagementAboveCap_IsCappedAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));

        // Act
        await ProcessAsync(CreateEngagement(1, "/", _start.AddMinutes(1), (int)TimeSpan.FromHours(5).TotalMilliseconds));

        // Assert
        var session = await GetSingleSessionAsync();
        session.Pageviews.ShouldHaveSingleItem().EngagedMilliseconds.ShouldBe((int)TimeSpan.FromMinutes(30).TotalMilliseconds);
    }

    [Fact]
    public async Task ProcessAsync_EngagementWithoutSession_IsDroppedAsync() {
        // Act
        await ProcessAsync(CreateEngagement(1, "/", _start, 1000));

        // Assert
        await using var context = _database.CreateContext();
        (await context.Sessions.CountAsync(TestCancellationToken)).ShouldBe(0);
        (await context.Pageviews.CountAsync(TestCancellationToken)).ShouldBe(0);
    }

    [Fact]
    public async Task ProcessAsync_EngagementForUnknownPath_IsDroppedAsync() {
        // Arrange
        await ProcessAsync(CreatePageview(1, "/", _start));

        // Act
        await ProcessAsync(CreateEngagement(1, "/other/", _start.AddSeconds(10), 1000));

        // Assert
        var session = await GetSingleSessionAsync();
        session.Pageviews.ShouldHaveSingleItem().EngagedMilliseconds.ShouldBe(0);
    }

    [Fact]
    public async Task ProcessAsync_SeveralEventsInOneUnitOfWork_SeesEarlierEventsAsync() {
        // Act
        await _database.ExecuteAsync(
            async context => {
                await _tracker.ProcessAsync(context, CreatePageview(1, "/", _start), TestCancellationToken);
                await _tracker.ProcessAsync(context, CreatePageview(1, "/blog/", _start.AddSeconds(20)), TestCancellationToken);
            },
            TestCancellationToken);

        // Assert
        var session = await GetSingleSessionAsync();
        session.PageviewCount.ShouldBe(2);
    }

    public void Dispose() =>
        _database.Dispose();

    private Task ProcessAsync(AnalyticsEvent analyticsEvent) =>
        _database.ExecuteAsync(context => _tracker.ProcessAsync(context, analyticsEvent, TestCancellationToken), TestCancellationToken);

    private async Task<AnalyticsSession> GetSingleSessionAsync() {
        await using var context = _database.CreateContext();
        return await context.Sessions
            .AsNoTracking()
            .Include(x => x.Pageviews)
            .SingleAsync(TestCancellationToken);
    }

    private static AnalyticsEvent CreatePageview(long visitorHash, string path, DateTimeOffset timestamp) =>
        new() {
            Type = AnalyticsEventType.Pageview,
            Timestamp = timestamp,
            Day = DateOnly.FromDateTime(timestamp.UtcDateTime),
            VisitorHash = visitorHash,
            Path = path,
            Device = "Desktop",
            Browser = "Firefox",
            OperatingSystem = "Linux"
        };

    private static AnalyticsEvent CreateEngagement(long visitorHash, string path, DateTimeOffset timestamp, int engagedMilliseconds) =>
        CreatePageview(visitorHash, path, timestamp) with {
            Type = AnalyticsEventType.Engagement,
            EngagedMilliseconds = engagedMilliseconds
        };
}
