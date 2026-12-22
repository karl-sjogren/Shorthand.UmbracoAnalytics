namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed record AnalyticsEventRequest(
    string? Type,
    string? Path,
    string? ContentKey,
    string? Referrer,
    string? UtmSource,
    int? EngagedMs,
    int? StatusCode);
