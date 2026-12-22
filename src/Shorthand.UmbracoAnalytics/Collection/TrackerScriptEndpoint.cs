using System.Net.Mime;
using Microsoft.AspNetCore.Http;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class TrackerScriptEndpoint {
    internal const string VersionQueryParameter = "v";
    internal const string VersionedCacheControl = "public, max-age=31536000, immutable";
    internal const string UnversionedCacheControl = "public, max-age=3600";

    private readonly ITrackerScriptProvider _scriptProvider;
    private readonly ILogger<TrackerScriptEndpoint> _logger;

    public TrackerScriptEndpoint(ITrackerScriptProvider scriptProvider, ILogger<TrackerScriptEndpoint> logger) {
        _scriptProvider = scriptProvider;
        _logger = logger;
    }

    public IResult Handle(HttpContext httpContext) {
        var script = _scriptProvider.GetScript();
        if(script is null) {
            _logger.LogWarning("The analytics tracker script is missing from the assembly, build the Shorthand.UmbracoAnalytics client first.");
            return Results.NotFound();
        }

        var request = httpContext.Request;
        var response = httpContext.Response;
        var etag = $"\"{script.Version}\"";

        // The tag helper links to the current version, which never changes content and can be cached for good.
        // Requests without a version, or with an old one from cached HTML, get a short lifetime instead.
        var isCurrentVersion = string.Equals(request.Query[VersionQueryParameter].ToString(), script.Version, StringComparison.Ordinal);
        response.Headers.CacheControl = isCurrentVersion ? VersionedCacheControl : UnversionedCacheControl;
        response.Headers.ETag = etag;

        if(string.Equals(request.Headers.IfNoneMatch.ToString(), etag, StringComparison.Ordinal)) {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }

        return Results.Bytes(script.Content, $"{MediaTypeNames.Text.JavaScript}; charset=utf-8");
    }
}
