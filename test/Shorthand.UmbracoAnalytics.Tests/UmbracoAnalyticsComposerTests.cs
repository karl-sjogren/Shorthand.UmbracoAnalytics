using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Processing;
using Shorthand.UmbracoAnalytics.Reporting;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace Shorthand.UmbracoAnalytics.Tests;

public class UmbracoAnalyticsComposerTests {
    [Fact]
    public void Compose_Always_RegistersDatabaseServices() {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Compose(services, []);

        // Assert
        var executor = services.Single(x => x.ServiceType == typeof(IAnalyticsDbContextExecutor));
        executor.ImplementationType.ShouldBe(typeof(UmbracoAnalyticsDbContextExecutor));
        executor.Lifetime.ShouldBe(ServiceLifetime.Singleton);

        services.ShouldContain(x => x.ServiceType == typeof(AnalyticsDbContext));
        services.ShouldContain(x =>
            x.ServiceType == typeof(INotificationAsyncHandler<UmbracoApplicationStartingNotification>)
            && x.ImplementationType == typeof(MigrateAnalyticsDatabaseHandler));
    }

    [Theory]
    [InlineData(typeof(IAnalyticsEventQueue), typeof(AnalyticsEventQueue))]
    [InlineData(typeof(IClientIpResolver), typeof(ClientIpResolver))]
    [InlineData(typeof(IDailySaltProvider), typeof(DailySaltProvider))]
    [InlineData(typeof(IAnalyticsQueryService), typeof(AnalyticsQueryService))]
    [InlineData(typeof(ISessionTracker), typeof(SessionTracker))]
    [InlineData(typeof(ITrackerScriptProvider), typeof(TrackerScriptProvider))]
    [InlineData(typeof(AnalyticsEventEndpoint), typeof(AnalyticsEventEndpoint))]
    [InlineData(typeof(TrackerScriptEndpoint), typeof(TrackerScriptEndpoint))]
    public void Compose_Always_RegistersCollectionServicesAsSingletons(Type serviceType, Type implementationType) {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Compose(services, []);

        // Assert
        var descriptor = services.Single(x => x.ServiceType == serviceType);
        descriptor.ImplementationType.ShouldBe(implementationType);
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void Compose_Always_RegistersWriterAndPipelineFilter() {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Compose(services, []);

        // Assert
        services.ShouldContain(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(AnalyticsWriterBackgroundService));
        services.ShouldContain(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(AnalyticsCleanupBackgroundService));

        using var serviceProvider = services.BuildServiceProvider();
        var pipelineOptions = serviceProvider.GetRequiredService<IOptions<UmbracoPipelineOptions>>().Value;
        pipelineOptions.PipelineFilters.ShouldContain(x => x.Name == "ShorthandUmbracoAnalytics");
    }

    [Fact]
    public void Compose_ConfigurationSection_BindsOptions() {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new Dictionary<string, string?> {
            ["UmbracoAnalytics:TimeZone"] = "Europe/Stockholm",
            ["UmbracoAnalytics:EndpointBasePath"] = "/_stats",
            ["UmbracoAnalytics:ClientIpHeaders:0"] = "X-Real-IP",
            ["UmbracoAnalytics:RetentionDays"] = "400"
        };

        // Act
        Compose(services, configuration);

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<UmbracoAnalyticsOptions>>().Value;
        options.TimeZone.ShouldBe("Europe/Stockholm");
        options.EndpointBasePath.ShouldBe("/_stats");
        options.RetentionDays.ShouldBe(400);
        options.GetClientIpHeaders().ShouldBe(["X-Real-IP"]);
    }

    [Fact]
    public void Compose_NoClientIpHeadersConfigured_UsesDefaults() {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Compose(services, []);

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<UmbracoAnalyticsOptions>>().Value;
        options.GetClientIpHeaders().ShouldBe(["CF-Connecting-IP", "X-Forwarded-For"]);
    }

    [Fact]
    public void Compose_InvalidConfiguration_FailsValidation() {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Compose(services, new Dictionary<string, string?> { ["UmbracoAnalytics:TimeZone"] = "Middle/Earth" });

        // Assert
        using var serviceProvider = services.BuildServiceProvider();
        Should.Throw<OptionsValidationException>(() => serviceProvider.GetRequiredService<IOptions<UmbracoAnalyticsOptions>>().Value);
    }

    private static void Compose(ServiceCollection services, Dictionary<string, string?> configuration) {
        var builder = A.Fake<IUmbracoBuilder>();
        A.CallTo(() => builder.Services).Returns(services);
        A.CallTo(() => builder.Config).Returns(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());

        new UmbracoAnalyticsComposer().Compose(builder);
    }
}
