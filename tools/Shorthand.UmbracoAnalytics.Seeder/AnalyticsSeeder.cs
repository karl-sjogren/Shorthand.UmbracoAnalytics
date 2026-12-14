using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Seeder;

public class AnalyticsSeeder : IAnalyticsSeeder {
    private const int _progressIntervalDays = 7;

    private readonly AnalyticsDbContext _context;
    private readonly IUmbracoPageReader _umbracoPageReader;
    private readonly IOptions<SeederOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AnalyticsSeeder> _logger;

    public AnalyticsSeeder(
            AnalyticsDbContext context,
            IUmbracoPageReader umbracoPageReader,
            IOptions<SeederOptions> options,
            TimeProvider timeProvider,
            ILogger<AnalyticsSeeder> logger) {
        _context = context;
        _umbracoPageReader = umbracoPageReader;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken) {
        var options = _options.Value;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
        var random = options.RandomSeed.HasValue ? new Random(options.RandomSeed.Value) : new Random();

        await _context.Database.MigrateAsync(cancellationToken);

        if(options.Clear) {
            await ClearAsync(cancellationToken);
        }

        var pages = await GetPagesAsync(options, random, cancellationToken);

        var now = _timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var firstDay = today.AddDays(-(options.Days - 1));

        var generator = new AnalyticsDataGenerator(random, pages, timeZone);
        var dailyTargets = generator.DistributePageviews(options.Pageviews, firstDay, options.Days, now);

        _logger.LogInformation("Seeding about {PageviewCount} page views from {FirstDay} to {LastDay} in time zone {TimeZone}.", options.Pageviews, firstDay, today, timeZone.Id);

        _context.ChangeTracker.AutoDetectChangesEnabled = false;

        var startedAt = _timeProvider.GetTimestamp();
        var totalSessions = 0;
        var totalPageviews = 0;

        for(var index = 0; index < dailyTargets.Count; index++) {
            var sessions = generator.GenerateDay(firstDay.AddDays(index), dailyTargets[index], now);

            _context.Sessions.AddRange(sessions);
            await _context.SaveChangesAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            totalSessions += sessions.Count;
            totalPageviews += sessions.Sum(x => x.PageviewCount);

            if((index + 1) % _progressIntervalDays == 0 || index == dailyTargets.Count - 1) {
                _logger.LogInformation("Seeded {DayCount} of {TotalDays} days, {SessionCount} sessions and {PageviewCount} page views so far.", index + 1, dailyTargets.Count, totalSessions, totalPageviews);
            }
        }

        _logger.LogInformation("Done. Seeded {SessionCount} sessions and {PageviewCount} page views in {Elapsed}.", totalSessions, totalPageviews, _timeProvider.GetElapsedTime(startedAt));
    }

    private async Task ClearAsync(CancellationToken cancellationToken) {
        var deletedPageviews = await _context.Pageviews.ExecuteDeleteAsync(cancellationToken);
        var deletedSessions = await _context.Sessions.ExecuteDeleteAsync(cancellationToken);

        _logger.LogInformation("Deleted {SessionCount} existing sessions and {PageviewCount} page views.", deletedSessions, deletedPageviews);
    }

    private async Task<IReadOnlyList<SeedPage>> GetPagesAsync(SeederOptions options, Random random, CancellationToken cancellationToken) {
        if(options.UseUmbracoContent) {
            var umbracoPages = await _umbracoPageReader.GetPagesAsync(cancellationToken);
            if(umbracoPages.Count > 0) {
                _logger.LogInformation("Using {PageCount} published Umbraco documents as pages.", umbracoPages.Count);

                return umbracoPages;
            }

            _logger.LogInformation("Found no published Umbraco documents, using generated pages instead.");
        }

        return GeneratedPages.Create(random);
    }
}
