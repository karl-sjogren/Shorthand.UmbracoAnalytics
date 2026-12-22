using System.Security.Cryptography;

namespace Shorthand.UmbracoAnalytics.Collection;

internal sealed class TrackerScriptProvider : ITrackerScriptProvider {
    internal const string ResourceName = "Shorthand.UmbracoAnalytics.tracker.js";

    private readonly Lazy<TrackerScript?> _script;

    public TrackerScriptProvider()
        : this(LoadEmbeddedScript) {
    }

    internal TrackerScriptProvider(Func<byte[]?> scriptLoader) {
        _script = new Lazy<TrackerScript?>(() => CreateScript(scriptLoader()));
    }

    public TrackerScript? GetScript() =>
        _script.Value;

    internal static string ComputeVersion(byte[] content) =>
        Convert.ToHexStringLower(SHA256.HashData(content))[..16];

    private static TrackerScript? CreateScript(byte[]? content) {
        if(content is null) {
            return null;
        }

        return new TrackerScript(content, ComputeVersion(content));
    }

    private static byte[]? LoadEmbeddedScript() {
        using var stream = typeof(TrackerScriptProvider).Assembly.GetManifestResourceStream(ResourceName);
        if(stream is null) {
            return null;
        }

        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);

        return memoryStream.ToArray();
    }
}
