namespace Shorthand.UmbracoAnalytics.Data;

public class AnalyticsPageview {
    public long Id { get; set; }
    public long SessionId { get; set; }
    public AnalyticsSession? Session { get; set; }
    public required long VisitorHash { get; set; }

    /// <summary>
    /// The local day of the page view, in the configured time zone.
    /// </summary>
    public required DateOnly Day { get; set; }

    public required DateTimeOffset Timestamp { get; set; }
    public required string Path { get; set; }
    public Guid? ContentKey { get; set; }

    /// <summary>
    /// The HTTP status code the page was served with, null when the tracker didn't report one.
    /// </summary>
    public int? StatusCode { get; set; }

    public int EngagedMilliseconds { get; set; }
}
