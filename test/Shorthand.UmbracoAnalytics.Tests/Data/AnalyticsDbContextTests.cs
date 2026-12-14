using Microsoft.EntityFrameworkCore;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Data;

public sealed class AnalyticsDbContextTests : IDisposable {
    private readonly SqliteAnalyticsDbContextExecutor _database = new();

    [Fact]
    public async Task SaveChangesAsync_SessionWithPageviews_RoundTripsAsync() {
        // Arrange
        var startedAt = new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.FromHours(1));
        var contentKey = Guid.NewGuid();

        await using(var context = _database.CreateContext()) {
            context.Sessions.Add(new AnalyticsSession {
                VisitorHash = 42,
                Day = new DateOnly(2026, 12, 13),
                StartedAt = startedAt,
                LastSeenAt = startedAt.AddMinutes(5),
                EntryPath = "/",
                ExitPath = "/blog/",
                PageviewCount = 2,
                Device = "Desktop",
                Browser = "Firefox",
                OperatingSystem = "Windows",
                Pageviews = [
                    new AnalyticsPageview { VisitorHash = 42, Day = new DateOnly(2026, 12, 13), Timestamp = startedAt, Path = "/" },
                    new AnalyticsPageview { VisitorHash = 42, Day = new DateOnly(2026, 12, 13), Timestamp = startedAt.AddMinutes(5), Path = "/blog/", ContentKey = contentKey }
                ]
            });

            // Act
            await context.SaveChangesAsync(TestCancellationToken);
        }

        // Assert
        await using var readContext = _database.CreateContext();
        var session = await readContext.Sessions
            .AsNoTracking()
            .Include(x => x.Pageviews)
            .SingleAsync(TestCancellationToken);

        session.StartedAt.ShouldBe(startedAt);
        session.Pageviews.Count.ShouldBe(2);
        session.Pageviews.ShouldContain(x => x.ContentKey == contentKey && x.Path == "/blog/");
    }

    [Fact]
    public async Task Sessions_FilterAndOrderByTimestamp_TranslatesOnSqliteAsync() {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
        await using(var context = _database.CreateContext()) {
            context.Sessions.AddRange(
                CreateSession(1, now.AddHours(-2)),
                CreateSession(2, now.AddMinutes(-10)),
                CreateSession(3, now.AddMinutes(-5)));
            await context.SaveChangesAsync(TestCancellationToken);
        }

        // Act
        await using var readContext = _database.CreateContext();
        var recentHashes = await readContext.Sessions
            .AsNoTracking()
            .Where(x => x.LastSeenAt >= now.AddMinutes(-30))
            .OrderByDescending(x => x.LastSeenAt)
            .Select(x => x.VisitorHash)
            .ToListAsync(TestCancellationToken);

        // Assert
        recentHashes.ShouldBe([3, 2]);
    }

    public void Dispose() =>
        _database.Dispose();

    private static AnalyticsSession CreateSession(long visitorHash, DateTimeOffset lastSeenAt) =>
        new() {
            VisitorHash = visitorHash,
            Day = DateOnly.FromDateTime(lastSeenAt.UtcDateTime),
            StartedAt = lastSeenAt,
            LastSeenAt = lastSeenAt,
            EntryPath = "/",
            ExitPath = "/",
            Device = "Desktop",
            Browser = "Chrome",
            OperatingSystem = "Windows"
        };
}
