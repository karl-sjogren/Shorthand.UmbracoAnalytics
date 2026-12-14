namespace Shorthand.UmbracoAnalytics.Seeder;

public interface IUmbracoPageReader {
    /// <summary>
    /// Returns the published documents with their paths, or an empty list when the database has no Umbraco content.
    /// </summary>
    Task<IReadOnlyList<SeedPage>> GetPagesAsync(CancellationToken cancellationToken);
}
