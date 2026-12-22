using System.Text;
using Shorthand.UmbracoAnalytics.Collection;

namespace Shorthand.UmbracoAnalytics.Tests.Collection;

public class TrackerScriptProviderTests {
    [Fact]
    public void GetScript_ScriptAvailable_ReturnsContentWithVersion() {
        // Arrange
        var content = Encoding.UTF8.GetBytes("(function(){})();");
        var provider = new TrackerScriptProvider(() => content);

        // Act
        var script = provider.GetScript();

        // Assert
        script.ShouldNotBeNull();
        script.Content.ToArray().ShouldBe(content);
        script.Version.ShouldBe(TrackerScriptProvider.ComputeVersion(content));
        script.Version.Length.ShouldBe(16);
    }

    [Fact]
    public void GetScript_ScriptMissing_ReturnsNull() {
        // Arrange
        var provider = new TrackerScriptProvider(() => null);

        // Act
        var script = provider.GetScript();

        // Assert
        script.ShouldBeNull();
    }

    [Fact]
    public void GetScript_CalledTwice_LoadsScriptOnce() {
        // Arrange
        var loadCount = 0;
        var provider = new TrackerScriptProvider(() => {
            loadCount++;
            return [1, 2, 3];
        });

        // Act
        provider.GetScript();
        provider.GetScript();

        // Assert
        loadCount.ShouldBe(1);
    }

    [Fact]
    public void ComputeVersion_DifferentContent_ReturnsDifferentVersions() {
        // Act
        var first = TrackerScriptProvider.ComputeVersion([1, 2, 3]);
        var second = TrackerScriptProvider.ComputeVersion([1, 2, 4]);

        // Assert
        first.ShouldNotBe(second);
    }

    [Fact]
    public void GetScript_EmbeddedResource_ReturnsBuiltTracker() {
        // Arrange
        var provider = new TrackerScriptProvider();

        // Act
        var script = provider.GetScript();

        // Assert
        script.ShouldNotBeNull();
        Encoding.UTF8.GetString(script.Content.Span).ShouldContain("sendBeacon");
    }
}
