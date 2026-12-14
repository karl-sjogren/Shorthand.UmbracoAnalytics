namespace Shorthand.UmbracoAnalytics.Collection;

public sealed record UserAgentClassification(string Device, string Browser, string OperatingSystem);

/// <summary>
/// Coarse classification only. The user agent itself is never stored.
/// </summary>
internal static class UserAgentClassifier {
    public const string Other = "Other";

    public static UserAgentClassification Classify(string userAgent) =>
        new(GetDevice(userAgent), GetBrowser(userAgent), GetOperatingSystem(userAgent));

    internal static string GetDevice(string userAgent) {
        var isAndroid = Contains(userAgent, "Android");

        if(Contains(userAgent, "iPad") || Contains(userAgent, "Tablet") || (isAndroid && !Contains(userAgent, "Mobile"))) {
            return "Tablet";
        }

        if(Contains(userAgent, "Mobi") || Contains(userAgent, "iPhone") || Contains(userAgent, "iPod") || isAndroid) {
            return "Mobile";
        }

        return "Desktop";
    }

    // Order matters, most browsers include the tokens of the browsers they are based on
    internal static string GetBrowser(string userAgent) {
        if(Contains(userAgent, "Edg/") || Contains(userAgent, "EdgA/") || Contains(userAgent, "EdgiOS/")) {
            return "Edge";
        }

        if(Contains(userAgent, "OPR/") || Contains(userAgent, "Opera")) {
            return "Opera";
        }

        if(Contains(userAgent, "SamsungBrowser/")) {
            return "Samsung Internet";
        }

        if(Contains(userAgent, "Vivaldi/")) {
            return "Vivaldi";
        }

        if(Contains(userAgent, "Firefox/") || Contains(userAgent, "FxiOS/")) {
            return "Firefox";
        }

        if(Contains(userAgent, "Chrome/") || Contains(userAgent, "CriOS/") || Contains(userAgent, "Chromium/")) {
            return "Chrome";
        }

        if(Contains(userAgent, "Safari/")) {
            return "Safari";
        }

        return Other;
    }

    internal static string GetOperatingSystem(string userAgent) {
        if(Contains(userAgent, "Windows")) {
            return "Windows";
        }

        if(Contains(userAgent, "iPhone") || Contains(userAgent, "iPad") || Contains(userAgent, "iPod")) {
            return "iOS";
        }

        if(Contains(userAgent, "Android")) {
            return "Android";
        }

        if(Contains(userAgent, "Mac OS X") || Contains(userAgent, "Macintosh")) {
            return "macOS";
        }

        if(Contains(userAgent, "CrOS")) {
            return "ChromeOS";
        }

        if(Contains(userAgent, "Linux")) {
            return "Linux";
        }

        return Other;
    }

    private static bool Contains(string userAgent, string value) =>
        userAgent.Contains(value, StringComparison.OrdinalIgnoreCase);
}
