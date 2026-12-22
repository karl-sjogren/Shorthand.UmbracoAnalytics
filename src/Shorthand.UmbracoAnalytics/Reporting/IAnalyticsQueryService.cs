namespace Shorthand.UmbracoAnalytics.Reporting;

public interface IAnalyticsQueryService {
    Task<AnalyticsSummary> GetSummaryAsync(AnalyticsQuery query, CancellationToken cancellationToken);
    Task<AnalyticsVisitorTotals> GetVisitorTotalsAsync(Guid? contentKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsTimeseriesPoint>> GetTimeseriesAsync(AnalyticsQuery query, AnalyticsInterval interval, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsTopPage>> GetTopPagesAsync(AnalyticsQuery query, AnalyticsListRequest list, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsStatusCodeItem>> GetStatusCodesAsync(AnalyticsQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsErrorPage>> GetErrorPagesAsync(AnalyticsQuery query, AnalyticsListRequest list, CancellationToken cancellationToken);
    Task<IReadOnlyList<AnalyticsBreakdownItem>> GetBreakdownAsync(AnalyticsQuery query, AnalyticsDimension dimension, AnalyticsListRequest list, CancellationToken cancellationToken);
    Task<int> GetCurrentVisitorsAsync(CancellationToken cancellationToken);
}
