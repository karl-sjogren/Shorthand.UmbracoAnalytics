using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Web;

namespace Shorthand.UmbracoAnalytics.TagHelpers;

/// <summary>
/// Renders the tracker script tag for the current page. Renders nothing when analytics is disabled or in preview.
/// </summary>
[HtmlTargetElement("umbraco-analytics-script", TagStructure = TagStructure.WithoutEndTag)]
public class AnalyticsScriptTagHelper : TagHelper {
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;

    public AnalyticsScriptTagHelper(IOptions<UmbracoAnalyticsOptions> options, IUmbracoContextAccessor umbracoContextAccessor) {
        _options = options;
        _umbracoContextAccessor = umbracoContextAccessor;
    }

    public string? Nonce { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output) {
        var options = _options.Value;
        _umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext);

        if(!options.Enabled || umbracoContext?.InPreviewMode == true) {
            output.SuppressOutput();
            return;
        }

        output.TagName = "script";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("src", $"{options.EndpointBasePath}/s.js");
        output.Attributes.SetAttribute(new TagHelperAttribute("defer"));
        output.Attributes.SetAttribute("data-endpoint", $"{options.EndpointBasePath}/e");

        var contentKey = umbracoContext?.PublishedRequest?.PublishedContent?.Key;
        if(contentKey is { } key && key != Guid.Empty) {
            output.Attributes.SetAttribute("data-content-key", key.ToString("D"));
        }

        if(!string.IsNullOrWhiteSpace(Nonce)) {
            output.Attributes.SetAttribute("nonce", Nonce);
        }
    }
}
