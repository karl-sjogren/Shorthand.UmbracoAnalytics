using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shorthand.UmbracoAnalytics.Collection;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AnalyticsEventRequest))]
internal sealed partial class AnalyticsJsonSerializerContext : JsonSerializerContext;
