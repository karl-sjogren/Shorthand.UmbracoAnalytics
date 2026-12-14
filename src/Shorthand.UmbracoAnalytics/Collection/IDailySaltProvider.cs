namespace Shorthand.UmbracoAnalytics.Collection;

public interface IDailySaltProvider {
    /// <summary>
    /// Gets today's salt, creating it on first use, and yesterday's salt if it still exists.
    /// </summary>
    Task<DailySalts> GetSaltsAsync(CancellationToken cancellationToken);
}
