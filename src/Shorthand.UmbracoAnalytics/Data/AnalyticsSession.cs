namespace Shorthand.UmbracoAnalytics.Data;

public class AnalyticsSession {
    public long Id { get; set; }

    /// <summary>
    /// The visitor hash from the latest event in the session. It changes when a session continues past midnight.
    /// </summary>
    public required long VisitorHash { get; set; }

    /// <summary>
    /// The local day the session started, in the configured time zone.
    /// </summary>
    public required DateOnly Day { get; set; }

    public required DateTimeOffset StartedAt { get; set; }
    public required DateTimeOffset LastSeenAt { get; set; }

    /// <summary>
    /// Seconds between <see cref="StartedAt"/> and <see cref="LastSeenAt"/>, stored so averages can be computed in the database.
    /// </summary>
    public int DurationSeconds { get; set; }
    public required string EntryPath { get; set; }
    public required string ExitPath { get; set; }
    public int PageviewCount { get; set; }
    public string? ReferrerSource { get; set; }
    public string? Country { get; set; }
    public required string Device { get; set; }
    public required string Browser { get; set; }
    public required string OperatingSystem { get; set; }

    public ICollection<AnalyticsPageview> Pageviews { get; set; } = [];
}
