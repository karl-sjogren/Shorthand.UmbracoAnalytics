namespace Shorthand.UmbracoAnalytics.Collection;

internal static class BotDetector {
    private static readonly string[] _markers = [
        "bot", "crawl", "spider", "slurp", "scrape", "headless", "lighthouse", "pagespeed", "preview",
        "facebookexternalhit", "embedly", "python-requests", "python-urllib", "curl/", "wget", "httpclient",
        "go-http-client", "java/", "okhttp", "axios", "node-fetch", "phantomjs", "puppeteer", "playwright",
        "selenium", "monitor", "uptime", "pingdom", "statuscake", "feedfetcher", "feedly", "inoreader"
    ];

    public static bool IsBot(string? userAgent) {
        if(string.IsNullOrWhiteSpace(userAgent)) {
            return true;
        }

        return _markers.Any(marker => userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }
}
