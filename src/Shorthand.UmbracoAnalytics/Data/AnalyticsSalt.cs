namespace Shorthand.UmbracoAnalytics.Data;

public class AnalyticsSalt {
    public required DateOnly Day { get; set; }
    public required byte[] Value { get; set; }
    public required DateTimeOffset CreatedAt { get; set; }
}
