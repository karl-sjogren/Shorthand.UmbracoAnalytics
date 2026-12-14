using System.Threading.Channels;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class AnalyticsEventQueue : IAnalyticsEventQueue {
    internal const int Capacity = 10_000;

    // Dropping the oldest events keeps the site responsive if the database is unavailable for a while
    private readonly Channel<AnalyticsEvent> _channel = Channel.CreateBounded<AnalyticsEvent>(new BoundedChannelOptions(Capacity) {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true
    });

    public ChannelReader<AnalyticsEvent> Reader => _channel.Reader;

    public bool TryEnqueue(AnalyticsEvent analyticsEvent) =>
        _channel.Writer.TryWrite(analyticsEvent);
}
