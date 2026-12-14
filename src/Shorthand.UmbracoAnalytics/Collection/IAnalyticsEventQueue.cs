using System.Threading.Channels;

namespace Shorthand.UmbracoAnalytics.Collection;

public interface IAnalyticsEventQueue {
    ChannelReader<AnalyticsEvent> Reader { get; }

    bool TryEnqueue(AnalyticsEvent analyticsEvent);
}
