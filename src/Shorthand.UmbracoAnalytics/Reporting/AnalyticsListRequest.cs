namespace Shorthand.UmbracoAnalytics.Reporting;

/// <summary>
/// One page of a ranked list, optionally limited to values containing <see cref="Search"/>.
/// </summary>
public sealed record AnalyticsListRequest(int Limit, int Offset = 0, string? Search = null) {
    internal const string LikeEscapeCharacter = @"\";

    /// <summary>
    /// A LIKE pattern matching values that contain the search text, or null when there is nothing to search for.
    /// </summary>
    internal string? GetSearchPattern() {
        if(string.IsNullOrWhiteSpace(Search)) {
            return null;
        }

        var escaped = Search
            .Trim()
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal)
            .Replace("[", @"\[", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
