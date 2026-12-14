using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Processing;
using Shorthand.UmbracoAnalytics.Tests.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests.Processing;

public sealed class AnalyticsWriterBackgroundServiceTests : IDisposable {
    private readonly AnalyticsEventQueue _queue = new();
    private readonly SqliteAnalyticsDbContextExecutor _database = new();
    private readonly ISessionTracker _sessionTracker = A.Fake<ISessionTracker>();
    private readonly FakeTimeProvider _timeProvider = new();

    [Fact]
    public async Task WriteBatchAsync_Events_ProcessesEachEventInOrderAsync() {
        // Arrange
        var events = new[] { CreateEvent("/a/"), CreateEvent("/b/"), CreateEvent("/c/") };
        var processed = new List<string>();
        A.CallTo(() => _sessionTracker.ProcessAsync(A<AnalyticsDbContext>._, A<AnalyticsEvent>._, A<CancellationToken>._))
            .Invokes((AnalyticsDbContext _, AnalyticsEvent analyticsEvent, CancellationToken _) => processed.Add(analyticsEvent.Path));

        var service = CreateService();

        // Act
        await service.WriteBatchAsync(events, TestCancellationToken);

        // Assert
        processed.ShouldBe(["/a/", "/b/", "/c/"]);
    }

    [Fact]
    public async Task WriteBatchAsync_EmptyBatch_DoesNothingAsync() {
        // Arrange
        var service = CreateService();

        // Act
        await service.WriteBatchAsync([], TestCancellationToken);

        // Assert
        A.CallTo(_sessionTracker).MustNotHaveHappened();
    }

    [Fact]
    public async Task WriteBatchAsync_TrackerThrows_LogsAndDropsBatchAsync() {
        // Arrange
        A.CallTo(() => _sessionTracker.ProcessAsync(A<AnalyticsDbContext>._, A<AnalyticsEvent>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("Database is gone"));

        var logger = new FakeLogger<AnalyticsWriterBackgroundService>();
        var service = CreateService(logger);

        // Act
        await service.WriteBatchAsync([CreateEvent("/")], TestCancellationToken);

        // Assert
        logger.LatestRecord.Level.ShouldBe(LogLevel.Error);
        logger.LatestRecord.Exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task ExecuteAsync_QueuedEvents_WritesThemAsync() {
        // Arrange
        var processedCount = 0;
        var allProcessed = new TaskCompletionSource();
        A.CallTo(() => _sessionTracker.ProcessAsync(A<AnalyticsDbContext>._, A<AnalyticsEvent>._, A<CancellationToken>._))
            .Invokes(() => {
                if(Interlocked.Increment(ref processedCount) == 3) {
                    allProcessed.TrySetResult();
                }
            });

        _queue.TryEnqueue(CreateEvent("/a/"));
        _queue.TryEnqueue(CreateEvent("/b/"));
        _queue.TryEnqueue(CreateEvent("/c/"));

        using var service = CreateService();

        // Act
        await service.StartAsync(TestCancellationToken);
        await allProcessed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestCancellationToken);
        await service.StopAsync(TestCancellationToken);

        // Assert
        processedCount.ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsync_MoreEventsThanBatchSize_SplitsIntoBatchesAsync() {
        // Arrange
        var batches = new List<int>();
        var currentBatch = 0;
        var processedCount = 0;
        var firstBatchDone = new TaskCompletionSource();

        A.CallTo(() => _sessionTracker.ProcessAsync(A<AnalyticsDbContext>._, A<AnalyticsEvent>._, A<CancellationToken>._))
            .Invokes(() => {
                currentBatch++;
                if(++processedCount == AnalyticsWriterBackgroundService.MaxBatchSize) {
                    batches.Add(currentBatch);
                    firstBatchDone.TrySetResult();
                }
            });

        for(var i = 0; i < AnalyticsWriterBackgroundService.MaxBatchSize + 5; i++) {
            _queue.TryEnqueue(CreateEvent($"/{i}/"));
        }

        using var service = CreateService();

        // Act
        await service.StartAsync(TestCancellationToken);
        await firstBatchDone.Task.WaitAsync(TimeSpan.FromSeconds(10), TestCancellationToken);
        await service.StopAsync(TestCancellationToken);

        // Assert
        batches.ShouldBe([AnalyticsWriterBackgroundService.MaxBatchSize]);
        processedCount.ShouldBe(AnalyticsWriterBackgroundService.MaxBatchSize);
    }

    public void Dispose() =>
        _database.Dispose();

    private AnalyticsWriterBackgroundService CreateService(ILogger<AnalyticsWriterBackgroundService>? logger = null) =>
        new(
            _queue,
            _database,
            _sessionTracker,
            _timeProvider,
            logger ?? NullLogger<AnalyticsWriterBackgroundService>.Instance);

    private static AnalyticsEvent CreateEvent(string path) =>
        new() {
            Type = AnalyticsEventType.Pageview,
            Timestamp = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero),
            Day = new DateOnly(2026, 12, 13),
            VisitorHash = 1,
            Path = path
        };
}
