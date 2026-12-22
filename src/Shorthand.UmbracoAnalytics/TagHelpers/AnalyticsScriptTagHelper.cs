using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Umbraco.Cms.Core.Web;

namespace Shorthand.UmbracoAnalytics.TagHelpers;

/// <summary>
/// Renders the tracker script tag for the current page. Renders nothing when analytics is disabled or in preview.
/// </summary>
[HtmlTargetElement("umbraco-analytics-script", TagStructure = TagStructure.WithoutEndTag)]
public class AnalyticsScriptTagHelper : TagHelper {
    private readonly IOptions<UmbracoAnalyticsOptions> _options;
    private readonly IUmbracoContextAccessor _umbracoContextAccessor;
    private readonly ITrackerScriptProvider _scriptProvider;

    public AnalyticsScriptTagHelper(IOptions<UmbracoAnalyticsOptions> options, IUmbracoContextAccessor umbracoContextAccessor, ITrackerScriptProvider scriptProvider) {
        _options = options;
        _umbracoContextAccessor = umbracoContextAccessor;
        _scriptProvider = scriptProvider;
    }

    public string? Nonce { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext? ViewContext { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output) {
        var options = _options.Value;
        _umbracoContextAccessor.TryGetUmbracoContext(out var umbracoContext);

        if(!options.Enabled || umbracoContext?.InPreviewMode == true) {
            output.SuppressOutput();
            return;
        }

        output.TagName = "script";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("src", GetScriptUrl(options.EndpointBasePath));
        output.Attributes.SetAttribute(new TagHelperAttribute("defer"));
        output.Attributes.SetAttribute("data-endpoint", $"{options.EndpointBasePath}/e");

        var contentKey = umbracoContext?.PublishedRequest?.PublishedContent?.Key;
        if(contentKey is { } key && key != Guid.Empty) {
            output.Attributes.SetAttribute("data-content-key", key.ToString("D"));
        }

        // Umbraco and the error handling middleware set the status code before the view renders, so 404 and 500 pages report it
        if(ViewContext?.HttpContext.Response.StatusCode is int statusCode) {
            output.Attributes.SetAttribute("data-status-code", statusCode.ToString(CultureInfo.InvariantCulture));
        }

        if(!string.IsNullOrWhiteSpace(Nonce)) {
            output.Attributes.SetAttribute("nonce", Nonce);
        }
    }

    private string GetScriptUrl(string endpointBasePath) {
        var scriptUrl = $"{endpointBasePath}/s.js";
        var script = _scriptProvider.GetScript();

        return script is null ? scriptUrl : $"{scriptUrl}?{TrackerScriptEndpoint.VersionQueryParameter}={script.Version}";
    }
}
