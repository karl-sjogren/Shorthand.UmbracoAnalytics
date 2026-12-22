using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public sealed class AnalyticsEventEndpointTests : IDisposable {
    private const string _clientIp = "203.0.113.7";
    private const string _userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private static readonly byte[] _currentSalt = Enumerable.Repeat((byte)1, 32).ToArray();
    private static readonly byte[] _previousSalt = Enumerable.Repeat((byte)2, 32).ToArray();

    private readonly AnalyticsEventQueue _queue = new();
    private readonly IClientIpResolver _clientIpResolver = A.Fake<IClientIpResolver>();
    private readonly IDailySaltProvider _saltProvider = A.Fake<IDailySaltProvider>();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
    private readonly UmbracoAnalyticsOptions _options = new();
    private readonly AnalyticsEventEndpoint _endpoint;

    public AnalyticsEventEndpointTests() {
        A.CallTo(() => _clientIpResolver.GetClientIp(A<HttpContext>._)).Returns(_clientIp);
        A.CallTo(() => _saltProvider.GetSaltsAsync(A<CancellationToken>._))
            .Returns(new DailySalts(new DateOnly(2026, 12, 13), _currentSalt, _previousSalt));

        _endpoint = new AnalyticsEventEndpoint(_queue, _clientIpResolver, _saltProvider, Options.Create(_options), _timeProvider);
    }

    [Fact]
    public async Task HandleAsync_ValidPageview_QueuesEventAsync() {
        // Arrange
        var contentKey = Guid.NewGuid();
        var httpContext = CreateHttpContext($$"""{"type":"pageview","path":"/blog/post/","contentKey":"{{contentKey}}","referrer":"https://www.google.com/search","utmSource":null}""");
        httpContext.Request.Headers["CF-IPCountry"] = "se";

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status202Accepted);

        var queued = ReadQueuedEvents().ShouldHaveSingleItem();
        queued.Type.ShouldBe(AnalyticsEventType.Pageview);
        queued.Path.ShouldBe("/blog/post/");
        queued.ContentKey.ShouldBe(contentKey);
        queued.ReferrerSource.ShouldBe("google.com");
        queued.Country.ShouldBe("SE");
        queued.Device.ShouldBe("Desktop");
        queued.Browser.ShouldBe("Chrome");
        queued.OperatingSystem.ShouldBe("Windows");
        queued.Day.ShouldBe(new DateOnly(2026, 12, 13));
        queued.Timestamp.ShouldBe(_timeProvider.GetUtcNow());
        queued.VisitorHash.ShouldBe(VisitorHasher.ComputeHash(_currentSalt, "example.com", _clientIp, _userAgent));
        queued.PreviousDayVisitorHash.ShouldBe(VisitorHasher.ComputeHash(_previousSalt, "example.com", _clientIp, _userAgent));
    }

    [Theory]
    [InlineData(200, 200)]
    [InlineData(404, 404)]
    [InlineData(500, 500)]
    [InlineData(0, null)]
    [InlineData(99, null)]
    [InlineData(600, null)]
    public async Task HandleAsync_PageviewWithStatusCode_QueuesValidStatusCodeAsync(int statusCode, int? expected) {
        // Arrange
        var httpContext = CreateHttpContext($$"""{"type":"pageview","path":"/missing/","statusCode":{{statusCode}}}""");

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status202Accepted);
        ReadQueuedEvents().ShouldHaveSingleItem().StatusCode.ShouldBe(expected);
    }

    [Fact]
    public async Task HandleAsync_PageviewWithoutStatusCode_QueuesEventWithoutStatusCodeAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""");

        // Act
        await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        ReadQueuedEvents().ShouldHaveSingleItem().StatusCode.ShouldBeNull();
    }

    [Fact]
    public async Task HandleAsync_ValidPageview_DoesNotKeepIpOrUserAgentAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""");

        // Act
        await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        var queued = ReadQueuedEvents().ShouldHaveSingleItem();
        var stringValues = typeof(AnalyticsEvent)
            .GetProperties()
            .Select(property => property.GetValue(queued)?.ToString() ?? string.Empty);

        stringValues.ShouldAllBe(value => !value.Contains(_clientIp, StringComparison.Ordinal) && !value.Contains("Mozilla", StringComparison.Ordinal));
    }

    [Fact]
    public async Task HandleAsync_NoPreviousSalt_LeavesPreviousHashEmptyAsync() {
        // Arrange
        A.CallTo(() => _saltProvider.GetSaltsAsync(A<CancellationToken>._))
            .Returns(new DailySalts(new DateOnly(2026, 12, 13), _currentSalt, null));
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""");

        // Act
        await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        ReadQueuedEvents().ShouldHaveSingleItem().PreviousDayVisitorHash.ShouldBeNull();
    }

    [Fact]
    public async Task HandleAsync_ValidEngagement_QueuesEngagedTimeAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"engagement","path":"/blog/post/","engagedMs":4200}""");

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status202Accepted);
        var queued = ReadQueuedEvents().ShouldHaveSingleItem();
        queued.Type.ShouldBe(AnalyticsEventType.Engagement);
        queued.EngagedMilliseconds.ShouldBe(4200);
    }

    [Fact]
    public async Task HandleAsync_Disabled_ReturnsNotFoundAsync() {
        // Arrange
        _options.Enabled = false;
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""");

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status404NotFound);
        ReadQueuedEvents().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_Bot_IgnoresEventAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""", userAgent: "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)");

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status204NoContent);
        ReadQueuedEvents().ShouldBeEmpty();
        A.CallTo(() => _saltProvider.GetSaltsAsync(A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData("https://evil.example.org", null)]
    [InlineData(null, "https://evil.example.org/page")]
    [InlineData("https://example.com:8443", null)]
    public async Task HandleAsync_ForeignOrigin_ReturnsForbiddenAsync(string? origin, string? referer) {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""", origin: origin, referer: referer);

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status403Forbidden);
        ReadQueuedEvents().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_NoOriginOrReferer_AcceptsEventAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/"}""", origin: null);

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status202Accepted);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"type":"click","path":"/"}""")]
    [InlineData("""{"type":"pageview"}""")]
    [InlineData("""{"type":"pageview","path":"blog"}""")]
    [InlineData("""{"type":"pageview","path":"/blog?page=2"}""")]
    [InlineData("""{"type":"pageview","path":"/blog#top"}""")]
    [InlineData("""{"type":"engagement","path":"/"}""")]
    [InlineData("""{"type":"engagement","path":"/","engagedMs":0}""")]
    public async Task HandleAsync_InvalidPayload_ReturnsBadRequestAsync(string body) {
        // Arrange
        var httpContext = CreateHttpContext(body);

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status400BadRequest);
        ReadQueuedEvents().ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_PathTooLong_ReturnsBadRequestAsync() {
        // Arrange
        var httpContext = CreateHttpContext($$"""{"type":"pageview","path":"/{{new string('a', AnalyticsEventEndpoint.MaxPathLength)}}"}""");

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task HandleAsync_BodyTooLarge_ReturnsPayloadTooLargeAsync() {
        // Arrange
        var httpContext = CreateHttpContext($$"""{"type":"pageview","path":"/","referrer":"{{new string('a', AnalyticsEventEndpoint.MaxBodyLength)}}"}""");
        httpContext.Request.ContentLength = null;

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status413PayloadTooLarge);
    }

    [Fact]
    public async Task HandleAsync_BodyExactlyAtLimit_AcceptsEventAsync() {
        // Arrange
        var json = """{"type":"pageview","path":"/"}""";
        var httpContext = CreateHttpContext(json.PadRight(AnalyticsEventEndpoint.MaxBodyLength));
        httpContext.Request.ContentLength = null;

        // Act
        var result = await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status202Accepted);
    }

    [Fact]
    public async Task HandleAsync_TooManyEventsFromOneVisitor_ReturnsTooManyRequestsAsync() {
        // Arrange
        for(var i = 0; i < AnalyticsEventEndpoint.MaxEventsPerMinute; i++) {
            await _endpoint.HandleAsync(CreateHttpContext("""{"type":"pageview","path":"/"}"""), TestCancellationToken);
        }

        // Act
        var result = await _endpoint.HandleAsync(CreateHttpContext("""{"type":"pageview","path":"/"}"""), TestCancellationToken);

        // Assert
        GetStatusCode(result).ShouldBe(StatusCodes.Status429TooManyRequests);
        ReadQueuedEvents().Count.ShouldBe(AnalyticsEventEndpoint.MaxEventsPerMinute);
    }

    [Fact]
    public async Task HandleAsync_InvalidContentKey_QueuesEventWithoutKeyAsync() {
        // Arrange
        var httpContext = CreateHttpContext("""{"type":"pageview","path":"/","contentKey":"not-a-guid"}""");

        // Act
        await _endpoint.HandleAsync(httpContext, TestCancellationToken);

        // Assert
        ReadQueuedEvents().ShouldHaveSingleItem().ContentKey.ShouldBeNull();
    }

    [Theory]
    [InlineData("SE", "SE")]
    [InlineData(" us ", "US")]
    [InlineData("XX", null)]
    [InlineData("T1", null)]
    [InlineData("SWE", null)]
    [InlineData("1A", null)]
    [InlineData("", null)]
    public void GetCountry_HeaderValue_ReturnsCountryCode(string headerValue, string? expected) {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["CF-IPCountry"] = headerValue;

        // Act
        var result = AnalyticsEventEndpoint.GetCountry(httpContext.Request, "CF-IPCountry");

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void GetCountry_NoHeaderConfigured_ReturnsNull() {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["CF-IPCountry"] = "SE";

        // Act
        var result = AnalyticsEventEndpoint.GetCountry(httpContext.Request, null);

        // Assert
        result.ShouldBeNull();
    }

    public void Dispose() =>
        _endpoint.Dispose();

    private List<AnalyticsEvent> ReadQueuedEvents() {
        var events = new List<AnalyticsEvent>();
        while(_queue.Reader.TryRead(out var analyticsEvent)) {
            events.Add(analyticsEvent);
        }

        return events;
    }

    private static int? GetStatusCode(IResult result) =>
        result.ShouldBeAssignableTo<IStatusCodeHttpResult>().StatusCode;

    private static DefaultHttpContext CreateHttpContext(string body, string userAgent = _userAgent, string? origin = "https://example.com", string? referer = null) {
        var bytes = Encoding.UTF8.GetBytes(body);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("example.com");
        httpContext.Request.Headers.UserAgent = userAgent;
        httpContext.Request.ContentType = "text/plain;charset=UTF-8";
        httpContext.Request.ContentLength = bytes.Length;
        httpContext.Request.Body = new MemoryStream(bytes);

        if(origin is not null) {
            httpContext.Request.Headers.Origin = origin;
        }

        if(referer is not null) {
            httpContext.Request.Headers.Referer = referer;
        }

        return httpContext;
    }
}
