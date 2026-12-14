using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Processing;

/// <summary>
/// Deletes salts that are no longer needed, which is what makes old visitor hashes impossible to recreate,
/// and data older than <see cref="UmbracoAnalyticsOptions.RetentionDays"/> when that is set.
/// </summary>
internal sealed class AnalyticsCleanupBackgroundService : BackgroundService {
    internal static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(1);
    internal static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);

    private readonly IAnalyticsDbContextExecutor _executor;
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AnalyticsCleanupBackgroundService> _logger;

    public AnalyticsCleanupBackgroundService(
            IAnalyticsDbContextExecutor executor,
            IOptions<UmbracoAnalyticsOptions> options,
            TimeProvider timeProvider,
            ILogger<AnalyticsCleanupBackgroundService> logger) {
        _executor = executor;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        try {
            // Gives Umbraco time to boot and apply the analytics migrations first
            await Task.Delay(InitialDelay, _timeProvider, stoppingToken);

            using var timer = new PeriodicTimer(CleanupInterval, _timeProvider);
            do {
                await CleanupAsync(stoppingToken);
            } while(await timer.WaitForNextTickAsync(stoppingToken));
        } catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) {
            // Shutting down
        }
    }

    internal async Task CleanupAsync(CancellationToken cancellationToken) {
        var options = _options.Value;
        var today = options.GetLocalDay(_timeProvider.GetUtcNow());

        // Yesterday's salt is kept so sessions can continue past midnight
        var oldestSaltDay = today.AddDays(-1);
        DateOnly? oldestDataDay = options.RetentionDays is int retentionDays ? today.AddDays(-retentionDays) : null;

        try {
            await _executor.ExecuteAsync(
                async context => {
                    var deletedSalts = await context
                        .Salts
                        .Where(x => x.Day < oldestSaltDay)
                        .ExecuteDeleteAsync(cancellationToken);

                    if(deletedSalts > 0) {
                        _logger.LogInformation("Deleted {SaltCount} expired analytics salts.", deletedSalts);
                    }

                    if(oldestDataDay is not DateOnly oldestDay) {
                        return;
                    }

                    var deletedPageviews = await context
                        .Pageviews
                        .Where(x => x.Session!.Day < oldestDay)
                        .ExecuteDeleteAsync(cancellationToken);

                    var deletedSessions = await context
                        .Sessions
                        .Where(x => x.Day < oldestDay)
                        .ExecuteDeleteAsync(cancellationToken);

                    if(deletedSessions > 0) {
                        _logger.LogInformation("Deleted {SessionCount} analytics sessions and {PageviewCount} pageviews older than {OldestDay}.", deletedSessions, deletedPageviews, oldestDay);
                    }
                },
                cancellationToken);
        } catch(Exception ex) when(ex is not OperationCanceledException) {
            _logger.LogError(ex, "Failed to clean up analytics data.");
        }
    }
}
