using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Seeder;

/// <summary>
/// Generates sessions and page views shaped like the ones the collector writes, with daily, weekly and hourly
/// patterns, occasional traffic spikes and plausible sources, countries and devices.
/// </summary>
internal sealed class AnalyticsDataGenerator {
    private const double _bounceRate = 0.55;
    private const double _continueSessionRate = 0.6;
    private const int _maxPageviewsPerSession = 15;
    private const double _sameDayReturnRate = 0.08;
    private const double _noEngagementRate = 0.15;
    private const double _medianEngagedMilliseconds = 40_000;
    private const double _spikeRate = 0.04;
    private const int _maxStartTimeAttempts = 20;
    private const double _notFoundRate = 0.03;
    private const double _serverErrorRate = 0.003;
    private static readonly int _maxEngagedMilliseconds = (int)TimeSpan.FromMinutes(30).TotalMilliseconds;

    // Relative traffic per local hour, quiet at night and busiest during office hours
    private static readonly double[] _hourWeights = [
        0.6, 0.4, 0.3, 0.25, 0.25, 0.35, 0.7, 1.3, 2.0, 2.4, 2.5, 2.4,
        2.3, 2.4, 2.4, 2.3, 2.1, 1.9, 1.8, 2.0, 2.2, 2.0, 1.5, 1.0
    ];

    private static readonly WeightedPicker<int> _hours = new(_hourWeights.Select((weight, hour) => (hour, weight)));

    // Old links and probing bots, none of them exist on the site
    private static readonly WeightedPicker<string> _missingPaths = new([
        ("/old-blog/", 5),
        ("/wp-login.php", 4),
        ("/products/discontinued/", 2),
        ("/contact-us/", 2),
        ("/sitemap.html", 1)
    ]);

    private static readonly WeightedPicker<string?> _sources = new([
        (null, 45),
        ("google.com", 30),
        ("bing.com", 4),
        ("duckduckgo.com", 3),
        ("github.com", 4),
        ("linkedin.com", 3),
        ("reddit.com", 3),
        ("news.ycombinator.com", 2),
        ("stackoverflow.com", 2),
        ("x.com", 1),
        ("facebook.com", 1),
        ("newsletter", 1),
        ("our.umbraco.com", 1)
    ]);

    private static readonly WeightedPicker<string?> _countries = new([
        ("SE", 30),
        ("US", 20),
        ("GB", 7),
        ("DE", 7),
        ("NL", 4),
        ("NO", 4),
        ("DK", 3),
        ("FI", 3),
        ("FR", 3),
        ("IN", 3),
        ("CA", 2),
        ("PL", 2),
        ("AU", 1),
        ("ES", 1),
        ("BR", 1),
        ("JP", 1),
        (null, 5)
    ]);

    private static readonly WeightedPicker<UserAgentClassification> _clients = new([
        (new("Desktop", "Chrome", "Windows"), 22),
        (new("Desktop", "Edge", "Windows"), 8),
        (new("Desktop", "Firefox", "Windows"), 5),
        (new("Desktop", "Opera", "Windows"), 1),
        (new("Desktop", "Chrome", "macOS"), 8),
        (new("Desktop", "Safari", "macOS"), 7),
        (new("Desktop", "Firefox", "Linux"), 3),
        (new("Desktop", "Chrome", "Linux"), 2),
        (new("Desktop", "Chrome", "ChromeOS"), 1),
        (new("Mobile", "Safari", "iOS"), 18),
        (new("Mobile", "Chrome", "Android"), 14),
        (new("Mobile", "Samsung Internet", "Android"), 3),
        (new("Tablet", "Safari", "iOS"), 3),
        (new("Tablet", "Chrome", "Android"), 1),
        (new("Desktop", "Other", "Other"), 1)
    ]);

    private readonly Random _random;
    private readonly TimeZoneInfo _timeZone;
    private readonly WeightedPicker<SeedPage> _pages;
    private readonly bool _hasSinglePage;

    public AnalyticsDataGenerator(Random random, IReadOnlyList<SeedPage> pages, TimeZoneInfo timeZone) {
        _random = random;
        _timeZone = timeZone;
        _hasSinglePage = pages.Count == 1;

        // The first page (the start page) stays the most popular, the rest get a random rank in a long tail
        var ranked = pages.ToArray();
        random.Shuffle(ranked.AsSpan(1));
        _pages = new WeightedPicker<SeedPage>(ranked.Select((page, rank) => (page, 1 / Math.Pow(rank + 1, 1.1))));
    }

    /// <summary>
    /// Splits the total over the days so that the daily counts add up to it exactly. The last day is today and only
    /// gets the share of the day that has passed.
    /// </summary>
    public IReadOnlyList<int> DistributePageviews(int total, DateOnly firstDay, int days, DateTimeOffset now) {
        var weights = new double[days];
        var spike = 1d;

        for(var index = 0; index < days; index++) {
            var day = firstDay.AddDays(index);
            var weekday = day.DayOfWeek switch {
                DayOfWeek.Saturday => 0.65,
                DayOfWeek.Sunday => 0.75,
                DayOfWeek.Friday => 0.9,
                _ => 1
            };

            var trend = 0.85 + (0.3 * index / Math.Max(1, days - 1));
            var noise = 0.8 + (_random.NextDouble() * 0.4);

            if(_random.NextDouble() < _spikeRate) {
                spike = 2.5 + (_random.NextDouble() * 2.5);
            }

            weights[index] = weekday * trend * noise * spike;
            spike = Math.Max(1, spike * 0.45);
        }

        weights[^1] *= GetElapsedShareOfDay(firstDay.AddDays(days - 1), now);

        var totalWeight = weights.Sum();
        var targets = new int[days];
        var cumulativeWeight = 0d;
        var assigned = 0;

        for(var index = 0; index < days; index++) {
            cumulativeWeight += weights[index];
            var cumulativeTarget = totalWeight > 0 ? (int)Math.Round(total * cumulativeWeight / totalWeight) : 0;
            targets[index] = cumulativeTarget - assigned;
            assigned = cumulativeTarget;
        }

        return targets;
    }

    public IReadOnlyList<AnalyticsSession> GenerateDay(DateOnly day, int pageviewTarget, DateTimeOffset now) {
        var sessions = new List<AnalyticsSession>();
        var visitors = new List<long>();
        var remaining = pageviewTarget;

        while(remaining > 0) {
            var startedAt = PickStartTime(day, now);
            if(startedAt is null) {
                break;
            }

            var visitorHash = PickVisitorHash(visitors);
            var pageviewCount = Math.Min(PickPageviewCount(), remaining);
            var session = CreateSession(day, startedAt.Value, visitorHash, pageviewCount, now);

            sessions.Add(session);
            remaining -= session.PageviewCount;
        }

        return sessions;
    }

    private AnalyticsSession CreateSession(DateOnly day, DateTimeOffset startedAt, long visitorHash, int pageviewCount, DateTimeOffset now) {
        var client = _clients.Pick(_random);
        var session = new AnalyticsSession {
            VisitorHash = visitorHash,
            Day = day,
            StartedAt = startedAt,
            LastSeenAt = startedAt,
            EntryPath = string.Empty,
            ExitPath = string.Empty,
            ReferrerSource = _sources.Pick(_random),
            Country = _countries.Pick(_random),
            Device = client.Device,
            Browser = client.Browser,
            OperatingSystem = client.OperatingSystem
        };

        var timestamp = startedAt;
        SeedPage? previousPage = null;

        for(var index = 0; index < pageviewCount && timestamp <= now; index++) {
            var page = PickPage(previousPage);
            var engagedMilliseconds = Math.Min(PickEngagedMilliseconds(), (int)(now - timestamp).TotalMilliseconds);
            var pageview = new AnalyticsPageview {
                VisitorHash = visitorHash,
                Day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timestamp, _timeZone).DateTime),
                Timestamp = timestamp,
                Path = page.Path,
                ContentKey = page.ContentKey,
                StatusCode = 200,
                EngagedMilliseconds = engagedMilliseconds
            };

            ApplyErrorStatus(pageview, previousPage);
            session.Pageviews.Add(pageview);

            session.LastSeenAt = timestamp.AddMilliseconds(engagedMilliseconds);
            previousPage = new SeedPage(pageview.Path, pageview.ContentKey);

            // Without an engagement event the time on the page is unknown, but reading it still took a while
            var secondsToNextPage = engagedMilliseconds == 0 ? _random.Next(5, 90) : _random.Next(2, 20);
            timestamp = session.LastSeenAt.AddSeconds(secondsToNextPage);
        }

        var pageviews = session.Pageviews.ToList();
        session.EntryPath = pageviews[0].Path;
        session.ExitPath = pageviews[^1].Path;
        session.PageviewCount = pageviews.Count;
        session.DurationSeconds = (int)(session.LastSeenAt - session.StartedAt).TotalSeconds;

        return session;
    }

    private DateTimeOffset? PickStartTime(DateOnly day, DateTimeOffset now) {
        for(var attempt = 0; attempt < _maxStartTimeAttempts; attempt++) {
            var local = day.ToDateTime(new TimeOnly(_hours.Pick(_random), _random.Next(60), _random.Next(60)));
            if(_timeZone.IsInvalidTime(local)) {
                continue;
            }

            var startedAt = new DateTimeOffset(local, _timeZone.GetUtcOffset(local)).ToUniversalTime();
            if(startedAt <= now) {
                return startedAt;
            }
        }

        // Early in the day the weighted hours have mostly not happened yet, pick any time that has
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        var dayStart = new DateTimeOffset(midnight, _timeZone.GetUtcOffset(midnight)).ToUniversalTime();
        if(dayStart > now) {
            return null;
        }

        return dayStart + ((now - dayStart) * _random.NextDouble());
    }

    private long PickVisitorHash(List<long> visitors) {
        if(visitors.Count > 0 && _random.NextDouble() < _sameDayReturnRate) {
            return visitors[_random.Next(visitors.Count)];
        }

        var visitorHash = _random.NextInt64(long.MinValue, long.MaxValue);
        visitors.Add(visitorHash);

        return visitorHash;
    }

    private int PickPageviewCount() {
        if(_random.NextDouble() < _bounceRate) {
            return 1;
        }

        var count = 2;
        while(count < _maxPageviewsPerSession && _random.NextDouble() < _continueSessionRate) {
            count++;
        }

        return count;
    }

    // A missing page is shown at the requested path, so it replaces the picked page unless that would repeat the previous path
    private void ApplyErrorStatus(AnalyticsPageview pageview, SeedPage? previousPage) {
        var roll = _random.NextDouble();
        if(roll < _notFoundRate) {
            var missingPath = _missingPaths.Pick(_random);
            if(string.Equals(missingPath, previousPage?.Path, StringComparison.Ordinal)) {
                return;
            }

            pageview.Path = missingPath;
            pageview.ContentKey = null;
            pageview.StatusCode = 404;
            return;
        }

        if(roll < _notFoundRate + _serverErrorRate) {
            pageview.StatusCode = 500;
        }
    }

    // The collector treats the same path twice in a row as a refresh, so consecutive page views never share a path
    private SeedPage PickPage(SeedPage? previousPage) {
        var page = _pages.Pick(_random);
        while(!_hasSinglePage && previousPage is not null && string.Equals(page.Path, previousPage.Path, StringComparison.Ordinal)) {
            page = _pages.Pick(_random);
        }

        return page;
    }

    private int PickEngagedMilliseconds() {
        if(_random.NextDouble() < _noEngagementRate) {
            return 0;
        }

        // Log-normal around the median, using a Box-Muller standard normal sample
        var normal = Math.Sqrt(-2 * Math.Log(1 - _random.NextDouble())) * Math.Cos(2 * Math.PI * _random.NextDouble());
        var milliseconds = Math.Exp(Math.Log(_medianEngagedMilliseconds) + normal);

        return (int)Math.Clamp(milliseconds, 1_000, _maxEngagedMilliseconds);
    }

    private double GetElapsedShareOfDay(DateOnly day, DateTimeOffset now) {
        var local = TimeZoneInfo.ConvertTime(now, _timeZone).DateTime;
        if(DateOnly.FromDateTime(local) != day) {
            return 1;
        }

        var elapsed = 0d;
        for(var hour = 0; hour < local.Hour; hour++) {
            elapsed += _hourWeights[hour];
        }

        elapsed += _hourWeights[local.Hour] * local.Minute / 60;

        return elapsed / _hourWeights.Sum();
    }
}
