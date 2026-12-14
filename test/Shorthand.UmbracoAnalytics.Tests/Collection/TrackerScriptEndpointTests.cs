using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class TrackerScriptEndpointTests {
    private static readonly byte[] _script = Encoding.UTF8.GetBytes("(function(){})();");

    [Fact]
    public void Handle_ScriptAvailable_ReturnsScriptWithCachingHeaders() {
        // Arrange
        var endpoint = new TrackerScriptEndpoint(() => _script, NullLogger<TrackerScriptEndpoint>.Instance);
        var httpContext = new DefaultHttpContext();

        // Act
        var result = endpoint.Handle(httpContext);

        // Assert
        var fileResult = result.ShouldBeOfType<FileContentHttpResult>();
        fileResult.FileContents.ToArray().ShouldBe(_script);
        fileResult.ContentType.ShouldBe("text/javascript; charset=utf-8");
        httpContext.Response.Headers.CacheControl.ToString().ShouldBe("public, max-age=3600");
        httpContext.Response.Headers.ETag.ToString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public void Handle_MatchingETag_ReturnsNotModified() {
        // Arrange
        var endpoint = new TrackerScriptEndpoint(() => _script, NullLogger<TrackerScriptEndpoint>.Instance);
        var firstContext = new DefaultHttpContext();
        endpoint.Handle(firstContext);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.IfNoneMatch = firstContext.Response.Headers.ETag;

        // Act
        var result = endpoint.Handle(httpContext);

        // Assert
        result.ShouldBeAssignableTo<IStatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status304NotModified);
    }

    [Fact]
    public void Handle_ScriptMissing_ReturnsNotFound() {
        // Arrange
        var endpoint = new TrackerScriptEndpoint(() => null, NullLogger<TrackerScriptEndpoint>.Instance);

        // Act
        var result = endpoint.Handle(new DefaultHttpContext());

        // Assert
        result.ShouldBeOfType<NotFound>();
    }

    [Fact]
    public void Handle_EmbeddedResource_ServesBuiltTracker() {
        // Arrange
        var endpoint = new TrackerScriptEndpoint(NullLogger<TrackerScriptEndpoint>.Instance);

        // Act
        var result = endpoint.Handle(new DefaultHttpContext());

        // Assert
        var fileResult = result.ShouldBeOfType<FileContentHttpResult>();
        Encoding.UTF8.GetString(fileResult.FileContents.Span).ShouldContain("sendBeacon");
    }
}
