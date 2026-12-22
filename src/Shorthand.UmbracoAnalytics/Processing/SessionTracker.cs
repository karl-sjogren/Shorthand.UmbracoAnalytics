using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Processing;

internal sealed class SessionTracker : ISessionTracker {
    private readonly IOptions<UmbracoAnalyticsOptions> _options;

    public SessionTracker(IOptions<UmbracoAnalyticsOptions> options) {
        _options = options;
    }

    public async Task ProcessAsync(AnalyticsDbContext context, AnalyticsEvent analyticsEvent, CancellationToken cancellationToken) {
        var session = await FindActiveSessionAsync(context, analyticsEvent, cancellationToken);

        if(analyticsEvent.Type == AnalyticsEventType.Pageview) {
            ApplyPageview(context, session, analyticsEvent);
        } else if(session is not null) {
            await ApplyEngagementAsync(context, session, analyticsEvent, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    // The previous day's hash lets a session continue past midnight when the salt rotates
    private Task<AnalyticsSession?> FindActiveSessionAsync(AnalyticsDbContext context, AnalyticsEvent analyticsEvent, CancellationToken cancellationToken) {
        var activeSince = analyticsEvent.Timestamp - _options.Value.SessionTimeout;
        var visitorHash = analyticsEvent.VisitorHash;
        var previousDayVisitorHash = analyticsEvent.PreviousDayVisitorHash ?? visitorHash;

        return context
            .Sessions
            .Where(x => (x.VisitorHash == visitorHash || x.VisitorHash == previousDayVisitorHash) && x.LastSeenAt >= activeSince)
            .OrderByDescending(x => x.LastSeenAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static void ApplyPageview(AnalyticsDbContext context, AnalyticsSession? session, AnalyticsEvent analyticsEvent) {
        if(session is null) {
            session = new AnalyticsSession {
                VisitorHash = analyticsEvent.VisitorHash,
                Day = analyticsEvent.Day,
                StartedAt = analyticsEvent.Timestamp,
                LastSeenAt = analyticsEvent.Timestamp,
                EntryPath = analyticsEvent.Path,
                ExitPath = analyticsEvent.Path,
                PageviewCount = 1,
                ReferrerSource = analyticsEvent.ReferrerSource,
                Country = analyticsEvent.Country,
                Device = analyticsEvent.Device,
                Browser = analyticsEvent.Browser,
                OperatingSystem = analyticsEvent.OperatingSystem
            };

            session.Pageviews.Add(CreatePageview(analyticsEvent));
            context.Sessions.Add(session);
            return;
        }

        session.VisitorHash = analyticsEvent.VisitorHash;
        UpdateLastSeen(session, analyticsEvent.Timestamp);

        // A refresh of the page the visitor is already on is not a new page view
        if(string.Equals(session.ExitPath, analyticsEvent.Path, StringComparison.Ordinal)) {
            return;
        }

        session.ExitPath = analyticsEvent.Path;
        session.PageviewCount++;
        session.Pageviews.Add(CreatePageview(analyticsEvent));
    }

    private async Task ApplyEngagementAsync(AnalyticsDbContext context, AnalyticsSession session, AnalyticsEvent analyticsEvent, CancellationToken cancellationToken) {
        var pageview = await context
            .Pageviews
            .Where(x => x.SessionId == session.Id && x.Path == analyticsEvent.Path)
            .OrderByDescending(x => x.Timestamp)
            .FirstOrDefaultAsync(cancellationToken);

        if(pageview is null) {
            return;
        }

        var maxEngagement = (int)_options.Value.MaxEngagementPerEvent.TotalMilliseconds;
        pageview.EngagedMilliseconds += Math.Min(analyticsEvent.EngagedMilliseconds, maxEngagement);

        session.VisitorHash = analyticsEvent.VisitorHash;
        UpdateLastSeen(session, analyticsEvent.Timestamp);
    }

    private static void UpdateLastSeen(AnalyticsSession session, DateTimeOffset timestamp) {
        if(timestamp <= session.LastSeenAt) {
            return;
        }

        session.LastSeenAt = timestamp;
        session.DurationSeconds = (int)(timestamp - session.StartedAt).TotalSeconds;
    }

    private static AnalyticsPageview CreatePageview(AnalyticsEvent analyticsEvent) =>
        new() {
            VisitorHash = analyticsEvent.VisitorHash,
            Day = analyticsEvent.Day,
            Timestamp = analyticsEvent.Timestamp,
            Path = analyticsEvent.Path,
            ContentKey = analyticsEvent.ContentKey,
            StatusCode = analyticsEvent.StatusCode
        };
}
