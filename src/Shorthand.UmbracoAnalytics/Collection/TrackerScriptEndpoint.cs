using System.Net.Mime;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class TrackerScriptEndpoint {
    internal const string ResourceName = "Shorthand.UmbracoAnalytics.tracker.js";

    private readonly Lazy<byte[]?> _script;
    private readonly Lazy<string?> _etag;
    private readonly ILogger<TrackerScriptEndpoint> _logger;

    public TrackerScriptEndpoint(ILogger<TrackerScriptEndpoint> logger)
        : this(LoadEmbeddedScript, logger) {
    }

    internal TrackerScriptEndpoint(Func<byte[]?> scriptLoader, ILogger<TrackerScriptEndpoint> logger) {
        _logger = logger;
        _script = new Lazy<byte[]?>(scriptLoader);
        _etag = new Lazy<string?>(() => _script.Value is { } script ? $"\"{Convert.ToHexStringLower(SHA256.HashData(script))[..16]}\"" : null);
    }

    public IResult Handle(HttpContext httpContext) {
        var script = _script.Value;
        if(script is null) {
            _logger.LogWarning("The analytics tracker script is missing from the assembly, build the Shorthand.UmbracoAnalytics client first.");
            return Results.NotFound();
        }

        var etag = _etag.Value!;
        var response = httpContext.Response;
        response.Headers.CacheControl = "public, max-age=3600";
        response.Headers.ETag = etag;

        if(string.Equals(httpContext.Request.Headers.IfNoneMatch.ToString(), etag, StringComparison.Ordinal)) {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }

        return Results.Bytes(script, $"{MediaTypeNames.Text.JavaScript}; charset=utf-8");
    }

    private static byte[]? LoadEmbeddedScript() {
        using var stream = typeof(TrackerScriptEndpoint).Assembly.GetManifestResourceStream(ResourceName);
        if(stream is null) {
            return null;
        }

        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);

        return memoryStream.ToArray();
    }
}
