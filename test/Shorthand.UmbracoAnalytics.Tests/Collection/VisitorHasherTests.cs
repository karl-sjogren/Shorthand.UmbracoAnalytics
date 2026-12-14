using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class VisitorHasherTests {
    private static readonly byte[] _salt = Enumerable.Range(0, 32).Select(x => (byte)x).ToArray();
    private const string _userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Gecko/20100101 Firefox/140.0";

    [Fact]
    public void ComputeHash_SameInput_ReturnsSameHash() {
        // Act
        var first = VisitorHasher.ComputeHash(_salt, "example.com", "203.0.113.7", _userAgent);
        var second = VisitorHasher.ComputeHash([.. _salt], "example.com", "203.0.113.7", _userAgent);

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void ComputeHash_HostCasing_IsIgnored() {
        // Act
        var lower = VisitorHasher.ComputeHash(_salt, "example.com", "203.0.113.7", _userAgent);
        var upper = VisitorHasher.ComputeHash(_salt, "EXAMPLE.com", "203.0.113.7", _userAgent);

        // Assert
        lower.ShouldBe(upper);
    }

    [Fact]
    public void ComputeHash_DifferentInputs_ReturnDifferentHashes() {
        // Arrange
        var otherSalt = _salt.Select(x => (byte)(x + 1)).ToArray();

        // Act
        var hashes = new[] {
            VisitorHasher.ComputeHash(_salt, "example.com", "203.0.113.7", _userAgent),
            VisitorHasher.ComputeHash(otherSalt, "example.com", "203.0.113.7", _userAgent),
            VisitorHasher.ComputeHash(_salt, "example.org", "203.0.113.7", _userAgent),
            VisitorHasher.ComputeHash(_salt, "example.com", "203.0.113.8", _userAgent),
            VisitorHasher.ComputeHash(_salt, "example.com", "203.0.113.7", $"{_userAgent} Extra")
        };

        // Assert
        hashes.Distinct().Count().ShouldBe(hashes.Length);
    }
}
