namespace Shorthand.UmbracoAnalytics.Collection;

public enum AnalyticsEventType {
    Pageview,
    Engagement
}

/// <summary>
/// An event ready to be stored. It never contains the IP address or user agent, only values derived from them.
/// </summary>
public sealed record AnalyticsEvent {
    public required AnalyticsEventType Type { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required DateOnly Day { get; init; }
    public required long VisitorHash { get; init; }
    public long? PreviousDayVisitorHash { get; init; }
    public required string Path { get; init; }
    public Guid? ContentKey { get; init; }
    public int? StatusCode { get; init; }
    public string? ReferrerSource { get; init; }
    public string? Country { get; init; }
    public string Device { get; init; } = UserAgentClassifier.Other;
    public string Browser { get; init; } = UserAgentClassifier.Other;
    public string OperatingSystem { get; init; } = UserAgentClassifier.Other;
    public int EngagedMilliseconds { get; init; }
}
