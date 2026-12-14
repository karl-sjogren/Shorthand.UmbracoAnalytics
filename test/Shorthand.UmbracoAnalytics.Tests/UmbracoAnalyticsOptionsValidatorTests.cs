namespace Shorthand.UmbracoAnalytics.Tests;

public class UmbracoAnalyticsOptionsValidatorTests {
    [Fact]
    public void Validate_DefaultOptions_Succeeds() {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();

        // Act
        var result = validator.Validate(null, new UmbracoAnalyticsOptions());

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("_sua")]
    [InlineData("/_sua/")]
    public void Validate_InvalidEndpointBasePath_Fails(string endpointBasePath) {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions { EndpointBasePath = endpointBasePath };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.EndpointBasePath));
    }

    [Theory]
    [InlineData("Europe/Stockholm")]
    [InlineData("W. Europe Standard Time")]
    [InlineData("UTC")]
    public void Validate_KnownTimeZone_Succeeds(string timeZone) {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions { TimeZone = timeZone };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Validate_UnknownTimeZone_Fails() {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions { TimeZone = "Middle/Earth" };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.TimeZone));
    }

    [Fact]
    public void Validate_NonPositiveTimeSpans_Fails() {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions {
            SessionTimeout = TimeSpan.Zero,
            MaxEngagementPerEvent = TimeSpan.FromSeconds(-1)
        };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.SessionTimeout));
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.MaxEngagementPerEvent));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_RetentionDaysBelowOne_Fails(int retentionDays) {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions { RetentionDays = retentionDays };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.RetentionDays));
    }

    [Fact]
    public void Validate_EmptyClientIpHeader_Fails() {
        // Arrange
        var validator = new UmbracoAnalyticsOptionsValidator();
        var options = new UmbracoAnalyticsOptions { ClientIpHeaders = ["CF-Connecting-IP", " "] };

        // Act
        var result = validator.Validate(null, options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(nameof(UmbracoAnalyticsOptions.ClientIpHeaders));
    }
}
