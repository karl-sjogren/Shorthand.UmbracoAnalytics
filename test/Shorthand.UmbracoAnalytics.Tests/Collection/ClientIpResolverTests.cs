using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class ClientIpResolverTests {
    [Fact]
    public void GetClientIp_CloudflareHeader_ReturnsHeaderValue() {
        // Arrange
        var httpContext = CreateHttpContext("10.0.0.1");
        httpContext.Request.Headers["CF-Connecting-IP"] = "203.0.113.7";
        httpContext.Request.Headers["X-Forwarded-For"] = "198.51.100.1";

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBe("203.0.113.7");
    }

    [Fact]
    public void GetClientIp_OnlyForwardedFor_ReturnsFirstAddress() {
        // Arrange
        var httpContext = CreateHttpContext("10.0.0.1");
        httpContext.Request.Headers["X-Forwarded-For"] = "198.51.100.1, 10.0.0.2, 10.0.0.3";

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBe("198.51.100.1");
    }

    [Fact]
    public void GetClientIp_NoHeaders_ReturnsRemoteAddress() {
        // Arrange
        var httpContext = CreateHttpContext("192.0.2.44");

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBe("192.0.2.44");
    }

    [Fact]
    public void GetClientIp_InvalidHeaderValue_FallsBackToNextSource() {
        // Arrange
        var httpContext = CreateHttpContext("192.0.2.44");
        httpContext.Request.Headers["CF-Connecting-IP"] = "not-an-ip";
        httpContext.Request.Headers["X-Forwarded-For"] = "198.51.100.9";

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBe("198.51.100.9");
    }

    [Fact]
    public void GetClientIp_ConfiguredHeaders_OnlyUsesThoseHeaders() {
        // Arrange
        var httpContext = CreateHttpContext("192.0.2.44");
        httpContext.Request.Headers["CF-Connecting-IP"] = "203.0.113.7";
        httpContext.Request.Headers["X-Real-IP"] = "198.51.100.20";

        // Act
        var result = CreateResolver(["X-Real-IP"]).GetClientIp(httpContext);

        // Assert
        result.ShouldBe("198.51.100.20");
    }

    [Fact]
    public void GetClientIp_NoAddressAtAll_ReturnsNull() {
        // Arrange
        var httpContext = new DefaultHttpContext();

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetClientIp_IPv4MappedRemoteAddress_ReturnsIPv4() {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.44").MapToIPv6();

        // Act
        var result = CreateResolver().GetClientIp(httpContext);

        // Assert
        result.ShouldBe("192.0.2.44");
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData(" 203.0.113.7 , 10.0.0.1", "203.0.113.7")]
    [InlineData("203.0.113.7:51234", "203.0.113.7")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    [InlineData("[2001:db8::1]:443", "2001:db8::1")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    public void TryParseFirstAddress_ValidValue_ReturnsAddress(string headerValue, string expected) {
        // Act
        var success = ClientIpResolver.TryParseFirstAddress(headerValue, out var address);

        // Assert
        success.ShouldBeTrue();
        address.ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    [InlineData("example.com")]
    public void TryParseFirstAddress_InvalidValue_ReturnsFalse(string headerValue) {
        // Act
        var success = ClientIpResolver.TryParseFirstAddress(headerValue, out var address);

        // Assert
        success.ShouldBeFalse();
        address.ShouldBeNull();
    }

    private static ClientIpResolver CreateResolver(string[]? headers = null) =>
        new(Options.Create(new UmbracoAnalyticsOptions { ClientIpHeaders = headers }));

    private static DefaultHttpContext CreateHttpContext(string remoteAddress) {
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);

        return httpContext;
    }
}
