namespace Shorthand.UmbracoAnalytics.Collection;

public sealed record DailySalts(DateOnly Day, byte[] Current, byte[]? Previous);
