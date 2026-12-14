using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class ReferrerNormalizerTests {
    [Theory]
    [InlineData("https://news.ycombinator.com/item?id=123", null, "news.ycombinator.com")]
    [InlineData("https://www.google.com/", null, "google.com")]
    [InlineData("https://WWW.Reddit.com/r/dotnet/comments/abc", null, "reddit.com")]
    [InlineData("android-app://com.google.android.gm/", null, "com.google.android.gm")]
    [InlineData("https://news.ycombinator.com/", "Newsletter", "newsletter")]
    [InlineData(null, " Mastodon ", "mastodon")]
    public void GetSource_ExternalReferrer_ReturnsSource(string? referrer, string? utmSource, string expected) {
        // Act
        var result = ReferrerNormalizer.GetSource(referrer, utmSource, "example.com");

        // Assert
        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("/relative/path")]
    [InlineData("https://example.com/blog/")]
    [InlineData("https://www.example.com/blog/")]
    [InlineData("https://EXAMPLE.com/")]
    public void GetSource_NoOrInternalReferrer_ReturnsNull(string? referrer) {
        // Act
        var result = ReferrerNormalizer.GetSource(referrer, null, "example.com");

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetSource_SiteHostWithWww_TreatsBareHostAsInternal() {
        // Act
        var result = ReferrerNormalizer.GetSource("https://example.com/", null, "www.example.com");

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public void GetSource_LongUtmSource_IsTruncated() {
        // Act
        var result = ReferrerNormalizer.GetSource(null, new string('a', 400), "example.com");

        // Assert
        result.ShouldNotBeNull();
        result.Length.ShouldBe(ReferrerNormalizer.MaxLength);
    }
}
