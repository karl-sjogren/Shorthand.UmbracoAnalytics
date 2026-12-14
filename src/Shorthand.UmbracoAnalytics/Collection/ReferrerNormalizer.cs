namespace Shorthand.UmbracoAnalytics.Collection;

internal static class ReferrerNormalizer {
    internal const int MaxLength = 256;

    /// <summary>
    /// Reduces a referrer to its source: an explicit utm_source/ref value, or the referring host without www.
    /// Internal navigation returns null.
    /// </summary>
    public static string? GetSource(string? referrer, string? utmSource, string siteHost) {
        if(!string.IsNullOrWhiteSpace(utmSource)) {
            return Truncate(utmSource.Trim().ToLowerInvariant());
        }

        if(string.IsNullOrWhiteSpace(referrer) || !Uri.TryCreate(referrer.Trim(), UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host)) {
            return null;
        }

        var host = StripWww(uri.Host.ToLowerInvariant());
        if(string.Equals(host, StripWww(siteHost.ToLowerInvariant()), StringComparison.Ordinal)) {
            return null;
        }

        return Truncate(host);
    }

    private static string StripWww(string host) =>
        host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;

    private static string Truncate(string value) =>
        value.Length > MaxLength ? value[..MaxLength] : value;
}
