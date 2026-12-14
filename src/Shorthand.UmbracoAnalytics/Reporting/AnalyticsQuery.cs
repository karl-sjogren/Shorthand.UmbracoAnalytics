namespace Shorthand.UmbracoAnalytics.Reporting;

/// <summary>
/// An inclusive range of local days in the configured time zone, optionally limited to one Umbraco content item.
/// </summary>
public sealed record AnalyticsQuery(DateOnly From, DateOnly To, Guid? ContentKey = null) {
    public int Days => To.DayNumber - From.DayNumber + 1;

    public AnalyticsQuery GetPreviousPeriod() =>
        this with { From = From.AddDays(-Days), To = From.AddDays(-1) };
}
