namespace Shorthand.UmbracoAnalytics.Seeder.Tests;

public class SeederOptionsValidatorTests {
    [Fact]
    public void Validate_ValidOptions_Succeeds() {
        // Arrange
        var validator = new SeederOptionsValidator();

        // Act
        var result = validator.Validate(null, CreateOptions());

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Validate_MissingConnectionString_Fails() {
        // Arrange
        var validator = new SeederOptionsValidator();
        var options = CreateOptions();
        options.ConnectionString = " ";

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, 1000, "UTC")]
    [InlineData(3651, 1000, "UTC")]
    [InlineData(90, 0, "UTC")]
    [InlineData(90, 1000, "Not/AZone")]
    public void Validate_InvalidValues_Fails(int days, int pageviews, string timeZone) {
        // Arrange
        var validator = new SeederOptionsValidator();
        var options = CreateOptions();
        options.Days = days;
        options.Pageviews = pageviews;
        options.TimeZone = timeZone;

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
    }

    private static SeederOptions CreateOptions() =>
        new() {
            ConnectionString = "Server=localhost;Database=Test"
        };
}
