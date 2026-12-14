namespace Shorthand.UmbracoAnalytics.Data;

/// <summary>
/// Runs work against the analytics database in a completed unit of work, so services don't depend on Umbraco's scope types.
/// </summary>
public interface IAnalyticsDbContextExecutor {
    Task<T> ExecuteAsync<T>(Func<AnalyticsDbContext, Task<T>> action, CancellationToken cancellationToken);
    Task ExecuteAsync(Func<AnalyticsDbContext, Task> action, CancellationToken cancellationToken);
}
