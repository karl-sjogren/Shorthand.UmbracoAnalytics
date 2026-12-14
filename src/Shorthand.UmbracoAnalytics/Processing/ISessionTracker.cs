using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Processing;

public interface ISessionTracker {
    /// <summary>
    /// Applies an event to the sessions and page views in the database and saves the result.
    /// </summary>
    Task ProcessAsync(AnalyticsDbContext context, AnalyticsEvent analyticsEvent, CancellationToken cancellationToken);
}
