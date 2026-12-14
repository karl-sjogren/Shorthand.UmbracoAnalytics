using Microsoft.Extensions.Options;

namespace Shorthand.UmbracoAnalytics.Seeder;

internal sealed class SeederOptionsValidator : IValidateOptions<SeederOptions> {
    private const int _maxDays = 3650;

    public ValidateOptionsResult Validate(string? name, SeederOptions options) {
        var failures = new List<string>();

        if(string.IsNullOrWhiteSpace(options.ConnectionString)) {
            failures.Add("A connection string is required. Pass --connection-string or set ConnectionStrings:umbracoDbDSN in user secrets.");
        }

        if(options.Days is < 1 or > _maxDays) {
            failures.Add($"Days must be between 1 and {_maxDays}.");
        }

        if(options.Pageviews < 1) {
            failures.Add("Pageviews must be at least 1.");
        }

        if(!TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _)) {
            failures.Add($"The time zone '{options.TimeZone}' could not be found.");
        }

        if(failures.Count > 0) {
            return ValidateOptionsResult.Fail(failures);
        }

        return ValidateOptionsResult.Success;
    }
}
