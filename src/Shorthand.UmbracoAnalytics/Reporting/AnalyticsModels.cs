namespace Shorthand.UmbracoAnalytics.Reporting;

/// <summary>
/// Visitor hashes rotate daily, so unique visitors over several days is the sum of each day's unique visitors.
/// </summary>
public sealed record AnalyticsTotals(
    int UniqueVisitors,
    int Pageviews,
    int Visits,
    double BounceRate,
    double AverageVisitDurationSeconds,
    double AverageTimeOnPageSeconds);

public sealed record AnalyticsSummary(AnalyticsTotals Current, AnalyticsTotals Previous);

public sealed record AnalyticsVisitorTotals(int Today, int ThisWeek, int ThisMonth);

public enum AnalyticsInterval {
    Hour,
    Day,
    Month
}

public sealed record AnalyticsTimeseriesPoint(DateTime Start, int Visitors, int Pageviews);

public sealed record AnalyticsTopPage(string Path, Guid? ContentKey, int Visitors, int Pageviews, double AverageTimeOnPageSeconds);

/// <summary>
/// A null status code means the tracker didn't report one, for page views collected before status codes were tracked.
/// </summary>
public sealed record AnalyticsStatusCodeItem(int? StatusCode, int Visitors, int Pageviews);

public sealed record AnalyticsErrorPage(string Path, int StatusCode, int Visitors, int Pageviews);

public enum AnalyticsDimension {
    Source,
    Country,
    Device,
    Browser,
    OperatingSystem,
    EntryPage,
    ExitPage
}

/// <summary>
/// A null value means the dimension is unknown, for sources that is direct traffic.
/// </summary>
public sealed record AnalyticsBreakdownItem(string? Value, int Visitors, int Visits);
