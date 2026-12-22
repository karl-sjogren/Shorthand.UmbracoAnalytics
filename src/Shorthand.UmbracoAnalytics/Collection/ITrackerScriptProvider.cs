namespace Shorthand.UmbracoAnalytics.Collection;

public interface ITrackerScriptProvider {
    /// <summary>
    /// Returns the tracker script, or null when the client was not built into the assembly.
    /// </summary>
    TrackerScript? GetScript();
}

/// <summary>
/// The tracker script and a version derived from its content, used to bust caches when the script changes.
/// </summary>
public sealed record TrackerScript(ReadOnlyMemory<byte> Content, string Version);
