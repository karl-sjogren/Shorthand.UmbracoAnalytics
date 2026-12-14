namespace Shorthand.UmbracoAnalytics;

public class UmbracoAnalyticsOptions {
    public const string SectionName = "UmbracoAnalytics";

    internal static readonly string[] DefaultClientIpHeaders = ["CF-Connecting-IP", "X-Forwarded-For"];

    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Base path for the tracker script and event endpoint. Avoid words like "analytics" since ad blockers target them.
    /// </summary>
    public string EndpointBasePath { get; set; } = "/_sua";

    /// <summary>
    /// Headers checked in order for the client IP before falling back to the connection's remote address.
    /// Leave unset to use <c>CF-Connecting-IP</c> followed by <c>X-Forwarded-For</c>.
    /// </summary>
    public string[]? ClientIpHeaders { get; set; }

    public string? CountryHeader { get; set; } = "CF-IPCountry";

    /// <summary>
    /// IANA or Windows time zone id used for day boundaries, both for salt rotation and for reports.
    /// </summary>
    public string TimeZone { get; set; } = "UTC";

    public TimeSpan SessionTimeout { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan MaxEngagementPerEvent { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Number of days to keep sessions and page views. Unset keeps them forever.
    /// </summary>
    public int? RetentionDays { get; set; }

    internal IReadOnlyList<string> GetClientIpHeaders() =>
        ClientIpHeaders ?? DefaultClientIpHeaders;

    internal TimeZoneInfo GetTimeZone() =>
        TimeZoneInfo.FindSystemTimeZoneById(TimeZone);

    internal DateOnly GetLocalDay(DateTimeOffset timestamp) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timestamp, GetTimeZone()).DateTime);
}
