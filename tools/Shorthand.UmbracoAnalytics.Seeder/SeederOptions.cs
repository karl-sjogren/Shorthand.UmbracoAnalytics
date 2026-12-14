namespace Shorthand.UmbracoAnalytics.Seeder;

public class SeederOptions {
    public const string SectionName = "Seeder";

    /// <summary>
    /// The SQL Server database to seed. Falls back to the <c>umbracoDbDSN</c> connection string.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Number of days to generate, ending today.
    /// </summary>
    public int Days { get; set; } = 90;

    /// <summary>
    /// Approximate total number of page views over all days.
    /// </summary>
    public int Pageviews { get; set; } = 30_000;

    /// <summary>
    /// Should match the site's <c>UmbracoAnalytics:TimeZone</c>, since it decides the day each row belongs to.
    /// </summary>
    public string TimeZone { get; set; } = "UTC";

    /// <summary>
    /// Makes the generated data repeatable.
    /// </summary>
    public int? RandomSeed { get; set; }

    /// <summary>
    /// Deletes all existing sessions and page views first.
    /// </summary>
    public bool Clear { get; set; }

    /// <summary>
    /// Uses the published documents in the Umbraco database as pages, so the analytics tab on documents shows data.
    /// </summary>
    public bool UseUmbracoContent { get; set; } = true;
}
