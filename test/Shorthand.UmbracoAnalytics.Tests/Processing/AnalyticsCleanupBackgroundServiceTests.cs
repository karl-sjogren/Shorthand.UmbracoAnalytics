using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Processing;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Processing;

public sealed class AnalyticsCleanupBackgroundServiceTests : IDisposable {
    private static readonly DateOnly _today = new(2026, 12, 13);

    private readonly SqliteAnalyticsDbContextExecutor _database = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
    private readonly UmbracoAnalyticsOptions _options = new();

    [Fact]
    public async Task CleanupAsync_OldSalts_KeepsTodayAndYesterdayAsync() {
        // Arrange
        await AddSaltAsync(_today);
        await AddSaltAsync(_today.AddDays(-1));
        await AddSaltAsync(_today.AddDays(-2));
        await AddSaltAsync(_today.AddDays(-30));

        // Act
        await CreateService().CleanupAsync(TestCancellationToken);

        // Assert
        await using var context = _database.CreateContext();
        var days = await context.Salts.Select(x => x.Day).OrderBy(x => x).ToListAsync(TestCancellationToken);
        days.ShouldBe([_today.AddDays(-1), _today]);
    }

    [Fact]
    public async Task CleanupAsync_NoRetention_KeepsAllSessionsAsync() {
        // Arrange
        await AddSessionAsync(_today.AddDays(-1000));

        // Act
        await CreateService().CleanupAsync(TestCancellationToken);

        // Assert
        await using var context = _database.CreateContext();
        (await context.Sessions.CountAsync(TestCancellationToken)).ShouldBe(1);
        (await context.Pageviews.CountAsync(TestCancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task CleanupAsync_Retention_DeletesOlderSessionsAndPageviewsAsync() {
        // Arrange
        _options.RetentionDays = 30;
        await AddSessionAsync(_today.AddDays(-31));
        await AddSessionAsync(_today.AddDays(-30));
        await AddSessionAsync(_today);

        // Act
        await CreateService().CleanupAsync(TestCancellationToken);

        // Assert
        await using var context = _database.CreateContext();
        var days = await context.Sessions.Select(x => x.Day).OrderBy(x => x).ToListAsync(TestCancellationToken);
        days.ShouldBe([_today.AddDays(-30), _today]);
        (await context.Pageviews.CountAsync(TestCancellationToken)).ShouldBe(2);
    }

    [Fact]
    public async Task CleanupAsync_LocalTimeZone_UsesLocalTodayAsync() {
        // Arrange
        _options.TimeZone = "Europe/Stockholm";
        _timeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 13, 23, 30, 0, TimeSpan.Zero));
        await AddSaltAsync(_today.AddDays(-1));
        await AddSaltAsync(_today);

        // Act
        await CreateService().CleanupAsync(TestCancellationToken);

        // Assert
        // It is already the 14th in Stockholm, so the salt from the 12th is no longer needed
        await using var context = _database.CreateContext();
        (await context.Salts.SingleAsync(TestCancellationToken)).Day.ShouldBe(_today);
    }

    [Fact]
    public async Task CleanupAsync_DatabaseFails_LogsErrorAsync() {
        // Arrange
        var executor = A.Fake<IAnalyticsDbContextExecutor>();
        A.CallTo(() => executor.ExecuteAsync(A<Func<AnalyticsDbContext, Task>>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("Database is gone"));

        var logger = new FakeLogger<AnalyticsCleanupBackgroundService>();
        var service = new AnalyticsCleanupBackgroundService(executor, Options.Create(_options), _timeProvider, logger);

        // Act
        await service.CleanupAsync(TestCancellationToken);

        // Assert
        logger.LatestRecord.Level.ShouldBe(LogLevel.Error);
    }

    public void Dispose() =>
        _database.Dispose();

    private AnalyticsCleanupBackgroundService CreateService() =>
        new(_database, Options.Create(_options), _timeProvider, NullLogger<AnalyticsCleanupBackgroundService>.Instance);

    private async Task AddSaltAsync(DateOnly day) {
        await using var context = _database.CreateContext();
        context.Salts.Add(new AnalyticsSalt {
            Day = day,
            Value = new byte[32],
            CreatedAt = _timeProvider.GetUtcNow()
        });

        await context.SaveChangesAsync(TestCancellationToken);
    }

    private async Task AddSessionAsync(DateOnly day) {
        var timestamp = new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

        await using var context = _database.CreateContext();
        context.Sessions.Add(new AnalyticsSession {
            VisitorHash = 1,
            Day = day,
            StartedAt = timestamp,
            LastSeenAt = timestamp,
            EntryPath = "/",
            ExitPath = "/",
            PageviewCount = 1,
            Device = "Desktop",
            Browser = "Firefox",
            OperatingSystem = "Linux",
            Pageviews = [
                new AnalyticsPageview {
                    VisitorHash = 1,
                    Day = day,
                    Timestamp = timestamp,
                    Path = "/"
                }
            ]
        });

        await context.SaveChangesAsync(TestCancellationToken);
    }
}
