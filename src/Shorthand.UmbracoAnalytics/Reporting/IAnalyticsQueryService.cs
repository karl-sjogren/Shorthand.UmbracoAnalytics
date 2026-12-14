namespace Shorthand.UmbracoAnalytics.Reporting;

public interface IAnalyticsQueryService {
    Task<AnalyticsSummary> GetSummaryAsync(AnalyticsQuery query, CancellationToken cancellationToken);
    Task<AnalyticsVisitorTotals> GetVisitorTotalsAsync(Guid? contentKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsTimeseriesPoint>> GetTimeseriesAsync(AnalyticsQuery query, AnalyticsInterval interval, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsTopPage>> GetTopPagesAsync(AnalyticsQuery query, int limit, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsBreakdownItem>> GetBreakdownAsync(AnalyticsQuery query, AnalyticsDimension dimension, int limit, CancellationToken cancellationToken);
    Task<int> GetCurrentVisitorsAsync(CancellationToken cancellationToken);
}
