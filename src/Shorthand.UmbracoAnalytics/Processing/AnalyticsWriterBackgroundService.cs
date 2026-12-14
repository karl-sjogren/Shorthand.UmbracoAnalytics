using Microsoft.Extensions.Hosting;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Processing;

/// <summary>
/// Writes queued events in batches, so a burst of traffic doesn't turn into one database round trip per request.
/// </summary>
internal sealed class AnalyticsWriterBackgroundService : BackgroundService {
    internal const int MaxBatchSize = 100;
    internal static readonly TimeSpan BatchInterval = TimeSpan.FromSeconds(2);

    private readonly IAnalyticsEventQueue _queue;
    private readonly IAnalyticsDbContextExecutor _executor;
    private readonly ISessionTracker _sessionTracker;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AnalyticsWriterBackgroundService> _logger;

    public AnalyticsWriterBackgroundService(
            IAnalyticsEventQueue queue,
            IAnalyticsDbContextExecutor executor,
            ISessionTracker sessionTracker,
            TimeProvider timeProvider,
            ILogger<AnalyticsWriterBackgroundService> logger) {
        _queue = queue;
        _executor = executor;
        _sessionTracker = sessionTracker;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        var reader = _queue.Reader;
        var batch = new List<AnalyticsEvent>(MaxBatchSize);

        try {
            while(await reader.WaitToReadAsync(stoppingToken)) {
                while(batch.Count < MaxBatchSize && reader.TryRead(out var analyticsEvent)) {
                    batch.Add(analyticsEvent);
                }

                await WriteBatchAsync(batch, stoppingToken);
                batch.Clear();

                // Waiting between writes lets events accumulate into the next batch
                await Task.Delay(BatchInterval, _timeProvider, stoppingToken);
            }
        } catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) {
            // Shutting down, events still in the queue are dropped
        }
    }

    internal async Task WriteBatchAsync(IReadOnlyList<AnalyticsEvent> batch, CancellationToken cancellationToken) {
        if(batch.Count == 0) {
            return;
        }

        try {
            await _executor.ExecuteAsync(
                async context => {
                    foreach(var analyticsEvent in batch) {
                        await _sessionTracker.ProcessAsync(context, analyticsEvent, cancellationToken);
                    }
                },
                cancellationToken);
        } catch(Exception ex) when(ex is not OperationCanceledException) {
            _logger.LogError(ex, "Failed to write a batch of {EventCount} analytics events, the batch was dropped.", batch.Count);
        }
    }
}
