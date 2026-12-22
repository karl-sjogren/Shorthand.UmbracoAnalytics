using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class TrackerScriptEndpointTests {
    private const string _version = "0123456789abcdef";
    private static readonly byte[] _content = Encoding.UTF8.GetBytes("(function(){})();");

    private readonly ITrackerScriptProvider _scriptProvider = A.Fake<ITrackerScriptProvider>();

    public TrackerScriptEndpointTests() {
        A.CallTo(() => _scriptProvider.GetScript()).Returns(new TrackerScript(_content, _version));
    }

    [Fact]
    public void Handle_CurrentVersion_ReturnsScriptCachedForGood() {
        // Arrange
        var endpoint = CreateEndpoint();
        var httpContext = CreateHttpContext($"?v={_version}");

        // Act
        var result = endpoint.Handle(httpContext);

        // Assert
        var fileResult = result.ShouldBeOfType<FileContentHttpResult>();
        fileResult.FileContents.ToArray().ShouldBe(_content);
        fileResult.ContentType.ShouldBe("text/javascript; charset=utf-8");
        httpContext.Response.Headers.CacheControl.ToString().ShouldBe("public, max-age=31536000, immutable");
        httpContext.Response.Headers.ETag.ToString().ShouldBe($"\"{_version}\"");
    }

    [Theory]
    [InlineData("")]
    [InlineData("?v=fedcba9876543210")]
    public void Handle_NoOrOldVersion_ReturnsScriptCachedForAnHour(string queryString) {
        // Arrange
        var endpoint = CreateEndpoint();
        var httpContext = CreateHttpContext(queryString);

        // Act
        var result = endpoint.Handle(httpContext);

        // Assert
        result.ShouldBeOfType<FileContentHttpResult>().FileContents.ToArray().ShouldBe(_content);
        httpContext.Response.Headers.CacheControl.ToString().ShouldBe("public, max-age=3600");
        httpContext.Response.Headers.ETag.ToString().ShouldBe($"\"{_version}\"");
    }

    [Fact]
    public void Handle_MatchingETag_ReturnsNotModified() {
        // Arrange
        var endpoint = CreateEndpoint();
        var httpContext = CreateHttpContext(string.Empty);
        httpContext.Request.Headers.IfNoneMatch = $"\"{_version}\"";

        // Act
        var result = endpoint.Handle(httpContext);

        // Assert
        result.ShouldBeAssignableTo<IStatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status304NotModified);
    }

    [Fact]
    public void Handle_ScriptMissing_ReturnsNotFound() {
        // Arrange
        A.CallTo(() => _scriptProvider.GetScript()).Returns(null);
        var endpoint = CreateEndpoint();

        // Act
        var result = endpoint.Handle(CreateHttpContext(string.Empty));

        // Assert
        result.ShouldBeOfType<NotFound>();
    }

    private TrackerScriptEndpoint CreateEndpoint() =>
        new(_scriptProvider, NullLogger<TrackerScriptEndpoint>.Instance);

    private static DefaultHttpContext CreateHttpContext(string queryString) {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString(queryString);

        return httpContext;
    }
}
