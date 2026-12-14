namespace Shorthand.UmbracoAnalytics.Seeder;

public interface IAnalyticsSeeder {
    Task SeedAsync(CancellationToken cancellationToken);
}
