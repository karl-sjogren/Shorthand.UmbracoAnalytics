using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Reporting;

internal sealed class AnalyticsQueryService : IAnalyticsQueryService {
    internal const int MinErrorStatusCode = 400;
    internal static readonly TimeSpan CurrentVisitorWindow = TimeSpan.FromMinutes(5);

    private readonly IAnalyticsDbContextExecutor _executor;
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly TimeProvider _timeProvider;

    public AnalyticsQueryService(IAnalyticsDbContextExecutor executor, IOptions<UmbracoAnalyticsOptions> options, TimeProvider timeProvider) {
        _executor = executor;
        _options = options;
        _timeProvider = timeProvider;
    }

    public Task<AnalyticsSummary> GetSummaryAsync(AnalyticsQuery query, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync(
            async context => new AnalyticsSummary(
                await GetTotalsAsync(context, query, cancellationToken),
                await GetTotalsAsync(context, query.GetPreviousPeriod(), cancellationToken)),
            cancellationToken);

    public Task<AnalyticsVisitorTotals> GetVisitorTotalsAsync(Guid? contentKey, CancellationToken cancellationToken) {
        var today = _options.Value.GetLocalDay(_timeProvider.GetUtcNow());
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        return _executor.ExecuteAsync(
            async context => new AnalyticsVisitorTotals(
                await CountVisitorsAsync(context, new AnalyticsQuery(today, today, contentKey), cancellationToken),
                await CountVisitorsAsync(context, new AnalyticsQuery(weekStart, today, contentKey), cancellationToken),
                await CountVisitorsAsync(context, new AnalyticsQuery(monthStart, today, contentKey), cancellationToken)),
            cancellationToken);
    }

    public Task<IReadOnlyList<AnalyticsTimeseriesPoint>> GetTimeseriesAsync(AnalyticsQuery query, AnalyticsInterval interval, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync(
            context => interval == AnalyticsInterval.Hour
                ? GetHourlyTimeseriesAsync(context, query, cancellationToken)
                : GetDailyTimeseriesAsync(context, query, interval, cancellationToken),
            cancellationToken);

    public Task<IReadOnlyList<AnalyticsTopPage>> GetTopPagesAsync(AnalyticsQuery query, AnalyticsListRequest list, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync<IReadOnlyList<AnalyticsTopPage>>(
            async context => {
                // Error responses are listed as error pages instead, page views from before status codes were tracked still count
                var pageviews = FilterPageviews(context, query).Where(x => x.StatusCode == null || x.StatusCode < MinErrorStatusCode);

                var searchPattern = list.GetSearchPattern();
                if(searchPattern is not null) {
                    pageviews = pageviews.Where(x => EF.Functions.Like(x.Path, searchPattern, AnalyticsListRequest.LikeEscapeCharacter));
                }

                var rows = await pageviews
                    .GroupBy(x => new { x.Path, x.ContentKey })
                    .Select(g => new {
                        g.Key.Path,
                        g.Key.ContentKey,
                        Visitors = g.Select(x => x.VisitorHash).Distinct().Count(),
                        Pageviews = g.Count(),
                        AverageEngagedMilliseconds = g.Where(x => x.EngagedMilliseconds > 0).Average(x => (double?)x.EngagedMilliseconds)
                    })
                    .OrderByDescending(x => x.Visitors)
                    .ThenByDescending(x => x.Pageviews)
                    .ThenBy(x => x.Path)
                    .Skip(list.Offset)
                    .Take(list.Limit)
                    .ToListAsync(cancellationToken);

                return rows
                    .Select(x => new AnalyticsTopPage(x.Path, x.ContentKey, x.Visitors, x.Pageviews, ToSeconds(x.AverageEngagedMilliseconds)))
                    .ToList();
            },
            cancellationToken);

    // There are only a handful of distinct status codes, so they are all returned without paging
    public Task<IReadOnlyList<AnalyticsStatusCodeItem>> GetStatusCodesAsync(AnalyticsQuery query, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync<IReadOnlyList<AnalyticsStatusCodeItem>>(
            async context => {
                var rows = await FilterPageviews(context, query)
                    .GroupBy(x => x.StatusCode)
                    .Select(g => new {
                        StatusCode = g.Key,
                        Visitors = g.Select(x => x.VisitorHash).Distinct().Count(),
                        Pageviews = g.Count()
                    })
                    .OrderByDescending(x => x.Pageviews)
                    .ThenBy(x => x.StatusCode)
                    .ToListAsync(cancellationToken);

                return rows
                    .Select(x => new AnalyticsStatusCodeItem(x.StatusCode, x.Visitors, x.Pageviews))
                    .ToList();
            },
            cancellationToken);

    public Task<IReadOnlyList<AnalyticsErrorPage>> GetErrorPagesAsync(AnalyticsQuery query, AnalyticsListRequest list, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync<IReadOnlyList<AnalyticsErrorPage>>(
            async context => {
                var pageviews = FilterPageviews(context, query).Where(x => x.StatusCode >= MinErrorStatusCode);

                var searchPattern = list.GetSearchPattern();
                if(searchPattern is not null) {
                    pageviews = pageviews.Where(x => EF.Functions.Like(x.Path, searchPattern, AnalyticsListRequest.LikeEscapeCharacter));
                }

                var rows = await pageviews
                    .GroupBy(x => new { x.Path, StatusCode = x.StatusCode!.Value })
                    .Select(g => new {
                        g.Key.Path,
                        g.Key.StatusCode,
                        Visitors = g.Select(x => x.VisitorHash).Distinct().Count(),
                        Pageviews = g.Count()
                    })
                    .OrderByDescending(x => x.Pageviews)
                    .ThenByDescending(x => x.Visitors)
                    .ThenBy(x => x.Path)
                    .ThenBy(x => x.StatusCode)
                    .Skip(list.Offset)
                    .Take(list.Limit)
                    .ToListAsync(cancellationToken);

                return rows
                    .Select(x => new AnalyticsErrorPage(x.Path, x.StatusCode, x.Visitors, x.Pageviews))
                    .ToList();
            },
            cancellationToken);

    public Task<IReadOnlyList<AnalyticsBreakdownItem>> GetBreakdownAsync(AnalyticsQuery query, AnalyticsDimension dimension, AnalyticsListRequest list, CancellationToken cancellationToken) =>
        _executor.ExecuteAsync<IReadOnlyList<AnalyticsBreakdownItem>>(
            async context => {
                var groups = FilterSessions(context, query).GroupBy(GetDimensionSelector(dimension));

                // Unknown values have no text to match, so a search leaves them out
                var searchPattern = list.GetSearchPattern();
                if(searchPattern is not null) {
                    groups = groups.Where(g => g.Key != null && EF.Functions.Like(g.Key, searchPattern, AnalyticsListRequest.LikeEscapeCharacter));
                }

                var rows = await groups
                    .Select(g => new {
                        Value = g.Key,
                        Visitors = g.Select(x => x.VisitorHash).Distinct().Count(),
                        Visits = g.Count()
                    })
                    .OrderByDescending(x => x.Visitors)
                    .ThenByDescending(x => x.Visits)
                    .ThenBy(x => x.Value)
                    .Skip(list.Offset)
                    .Take(list.Limit)
                    .ToListAsync(cancellationToken);

                return rows
                    .Select(x => new AnalyticsBreakdownItem(x.Value, x.Visitors, x.Visits))
                    .ToList();
            },
            cancellationToken);

    public Task<int> GetCurrentVisitorsAsync(CancellationToken cancellationToken) {
        var activeSince = _timeProvider.GetUtcNow() - CurrentVisitorWindow;

        return _executor.ExecuteAsync(
            context => context
                .Sessions
                .AsNoTracking()
                .Where(x => x.LastSeenAt >= activeSince)
                .Select(x => x.VisitorHash)
                .Distinct()
                .CountAsync(cancellationToken),
            cancellationToken);
    }

    private static async Task<AnalyticsTotals> GetTotalsAsync(AnalyticsDbContext context, AnalyticsQuery query, CancellationToken cancellationToken) {
        var pageviews = FilterPageviews(context, query);
        var sessions = FilterSessions(context, query);

        var visitors = await CountVisitorsAsync(context, query, cancellationToken);
        var pageviewCount = await pageviews.CountAsync(cancellationToken);
        var averageEngagedMilliseconds = await pageviews
            .Where(x => x.EngagedMilliseconds > 0)
            .AverageAsync(x => (double?)x.EngagedMilliseconds, cancellationToken);

        var visits = await sessions.CountAsync(cancellationToken);
        var bounces = await sessions.CountAsync(x => x.PageviewCount == 1, cancellationToken);
        var averageDurationSeconds = await sessions.AverageAsync(x => (double?)x.DurationSeconds, cancellationToken);

        return new AnalyticsTotals(
            visitors,
            pageviewCount,
            visits,
            visits == 0 ? 0 : (double)bounces / visits,
            averageDurationSeconds ?? 0,
            ToSeconds(averageEngagedMilliseconds));
    }

    // A hash only exists for a single day, so a distinct count over a range equals the sum of daily unique visitors
    private static Task<int> CountVisitorsAsync(AnalyticsDbContext context, AnalyticsQuery query, CancellationToken cancellationToken) =>
        FilterPageviews(context, query)
            .Select(x => x.VisitorHash)
            .Distinct()
            .CountAsync(cancellationToken);

    private static async Task<IReadOnlyList<AnalyticsTimeseriesPoint>> GetDailyTimeseriesAsync(AnalyticsDbContext context, AnalyticsQuery query, AnalyticsInterval interval, CancellationToken cancellationToken) {
        var rows = await FilterPageviews(context, query)
            .GroupBy(x => x.Day)
            .Select(g => new {
                Day = g.Key,
                Visitors = g.Select(x => x.VisitorHash).Distinct().Count(),
                Pageviews = g.Count()
            })
            .ToDictionaryAsync(x => x.Day, cancellationToken);

        var days = Enumerable
            .Range(0, query.Days)
            .Select(offset => query.From.AddDays(offset))
            .Select(day => rows.TryGetValue(day, out var row)
                ? new AnalyticsTimeseriesPoint(day.ToDateTime(TimeOnly.MinValue), row.Visitors, row.Pageviews)
                : new AnalyticsTimeseriesPoint(day.ToDateTime(TimeOnly.MinValue), 0, 0));

        if(interval == AnalyticsInterval.Day) {
            return days.ToList();
        }

        return days
            .GroupBy(x => new DateTime(x.Start.Year, x.Start.Month, 1))
            .Select(g => new AnalyticsTimeseriesPoint(g.Key, g.Sum(x => x.Visitors), g.Sum(x => x.Pageviews)))
            .ToList();
    }

    // Hours depend on the time zone, so the page views are bucketed after loading. Only used for short ranges
    private async Task<IReadOnlyList<AnalyticsTimeseriesPoint>> GetHourlyTimeseriesAsync(AnalyticsDbContext context, AnalyticsQuery query, CancellationToken cancellationToken) {
        var timeZone = _options.Value.GetTimeZone();
        var pageviews = await FilterPageviews(context, query)
            .Select(x => new { x.Timestamp, x.VisitorHash })
            .ToListAsync(cancellationToken);

        var buckets = pageviews
            .GroupBy(x => {
                var local = TimeZoneInfo.ConvertTime(x.Timestamp, timeZone).DateTime;
                return new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0, DateTimeKind.Unspecified);
            })
            .ToDictionary(g => g.Key, g => (Visitors: g.Select(x => x.VisitorHash).Distinct().Count(), Pageviews: g.Count()));

        var start = query.From.ToDateTime(TimeOnly.MinValue);
        return Enumerable
            .Range(0, query.Days * 24)
            .Select(offset => start.AddHours(offset))
            .Select(hour => buckets.TryGetValue(hour, out var bucket)
                ? new AnalyticsTimeseriesPoint(hour, bucket.Visitors, bucket.Pageviews)
                : new AnalyticsTimeseriesPoint(hour, 0, 0))
            .ToList();
    }

    private static IQueryable<AnalyticsPageview> FilterPageviews(AnalyticsDbContext context, AnalyticsQuery query) {
        var pageviews = context
            .Pageviews
            .AsNoTracking()
            .Where(x => x.Day >= query.From && x.Day <= query.To);

        if(query.ContentKey is { } contentKey) {
            pageviews = pageviews.Where(x => x.ContentKey == contentKey);
        }

        return pageviews;
    }

    private static IQueryable<AnalyticsSession> FilterSessions(AnalyticsDbContext context, AnalyticsQuery query) {
        var sessions = context
            .Sessions
            .AsNoTracking()
            .Where(x => x.Day >= query.From && x.Day <= query.To);

        if(query.ContentKey is { } contentKey) {
            sessions = sessions.Where(x => x.Pageviews.Any(pageview => pageview.ContentKey == contentKey));
        }

        return sessions;
    }

    private static Expression<Func<AnalyticsSession, string?>> GetDimensionSelector(AnalyticsDimension dimension) =>
        dimension switch {
            AnalyticsDimension.Source => x => x.ReferrerSource,
            AnalyticsDimension.Country => x => x.Country,
            AnalyticsDimension.Device => x => x.Device,
            AnalyticsDimension.Browser => x => x.Browser,
            AnalyticsDimension.OperatingSystem => x => x.OperatingSystem,
            AnalyticsDimension.EntryPage => x => x.EntryPath,
            AnalyticsDimension.ExitPage => x => x.ExitPath,
            _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, "Unknown analytics dimension.")
        };

    private static double ToSeconds(double? milliseconds) =>
        milliseconds is null ? 0 : milliseconds.Value / 1000;
}
