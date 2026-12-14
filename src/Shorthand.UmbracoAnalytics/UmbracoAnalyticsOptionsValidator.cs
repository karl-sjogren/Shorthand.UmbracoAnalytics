using Microsoft.Extensions.Options;

namespace Shorthand.UmbracoAnalytics;

internal sealed class UmbracoAnalyticsOptionsValidator : IValidateOptions<UmbracoAnalyticsOptions> {
    public ValidateOptionsResult Validate(string? name, UmbracoAnalyticsOptions options) {
        var failures = new List<string>();

        if(string.IsNullOrWhiteSpace(options.EndpointBasePath)
            || !options.EndpointBasePath.StartsWith('/', StringComparison.Ordinal)
            || options.EndpointBasePath.EndsWith('/', StringComparison.Ordinal)) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.EndpointBasePath)} must start with a slash and must not end with one.");
        }

        if(!TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _)) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.TimeZone)} '{options.TimeZone}' is not a known time zone.");
        }

        if(options.SessionTimeout <= TimeSpan.Zero) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.SessionTimeout)} must be positive.");
        }

        if(options.MaxEngagementPerEvent <= TimeSpan.Zero) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.MaxEngagementPerEvent)} must be positive.");
        }

        if(options.RetentionDays is < 1) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.RetentionDays)} must be at least one day when set.");
        }

        if(options.ClientIpHeaders?.Any(string.IsNullOrWhiteSpace) == true) {
            failures.Add($"{nameof(UmbracoAnalyticsOptions.ClientIpHeaders)} must not contain empty header names.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
