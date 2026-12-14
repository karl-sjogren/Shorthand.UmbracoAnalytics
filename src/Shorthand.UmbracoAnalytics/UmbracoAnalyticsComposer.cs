using Shorthand.UmbracoAnalytics.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Shorthand.UmbracoAnalytics;

public class UmbracoAnalyticsComposer : IComposer {
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddUmbracoAnalytics();
}
