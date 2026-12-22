using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shorthand.UmbracoAnalytics.TestHelpers;

namespace Shorthand.UmbracoAnalytics.Tests;

public class UmbracoAnalyticsOptionsSchemaTests {
    private const string _schemaResourceName = "appsettings-schema.Shorthand.UmbracoAnalytics.json";

    [Fact]
    public async Task Schema_Properties_MatchOptionsPropertiesAsync() {
        // Arrange
        var expected = GetOptionsProperties()
            .Select(x => x.Name)
            .Order(StringComparer.Ordinal);

        // Act
        var schemaProperties = await GetSchemaPropertiesAsync();

        // Assert
        schemaProperties
            .Select(x => x.Key)
            .Order(StringComparer.Ordinal)
            .ShouldBe(expected);
    }

    [Fact]
    public async Task Schema_Defaults_MatchOptionsDefaultsAsync() {
        // Arrange
        var options = new UmbracoAnalyticsOptions();
        var expected = GetOptionsProperties()
            .ToDictionary(x => x.Name, x => FormatDefault(GetEffectiveValue(options, x)));

        // Act
        var schemaProperties = await GetSchemaPropertiesAsync();
        var actual = schemaProperties
            .ToDictionary(x => x.Key, x => x.Value?["default"]?.ToJsonString());

        // Assert
        actual.ShouldBe(expected);
    }

    private static async Task<JsonObject> GetSchemaPropertiesAsync() {
        var json = await Resources.GetStringAsync(_schemaResourceName);
        var schema = JsonNode.Parse(json)!;

        return schema["properties"]![UmbracoAnalyticsOptions.SectionName]!["properties"]!.AsObject();
    }

    private static PropertyInfo[] GetOptionsProperties() =>
        typeof(UmbracoAnalyticsOptions).GetProperties(BindingFlags.Public | BindingFlags.Instance);

    // Unset client IP headers fall back to a built-in list, which is what the schema documents as the default
    private static object? GetEffectiveValue(UmbracoAnalyticsOptions options, PropertyInfo property) =>
        property.Name == nameof(UmbracoAnalyticsOptions.ClientIpHeaders)
            ? options.GetClientIpHeaders()
            : property.GetValue(options);

    private static string? FormatDefault(object? value) {
        return value switch {
            null => null,
            TimeSpan timeSpan => JsonSerializer.Serialize(timeSpan.ToString("c", CultureInfo.InvariantCulture)),
            _ => JsonSerializer.Serialize(value)
        };
    }
}
