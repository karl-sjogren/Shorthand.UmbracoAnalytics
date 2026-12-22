using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Api;
using Shorthand.UmbracoAnalytics.Collection;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Processing;
using Shorthand.UmbracoAnalytics.Reporting;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Persistence.EFCore;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using Umbraco.Extensions;

namespace Shorthand.UmbracoAnalytics.Extensions;

public static partial class IUmbracoBuilderExtensions {
    extension(IUmbracoBuilder builder) {
        public IUmbracoBuilder AddUmbracoAnalytics() {
            builder.Services
                .AddOptions<UmbracoAnalyticsOptions>()
                .Bind(builder.Config.GetSection(UmbracoAnalyticsOptions.SectionName))
                .ValidateOnStart();

            builder.Services.AddSingleton<IValidateOptions<UmbracoAnalyticsOptions>, UmbracoAnalyticsOptionsValidator>();

            builder.Services.AddUmbracoDbContext<AnalyticsDbContext>(
                (DbContextOptionsBuilder options, string? connectionString, string? providerName, IServiceProvider? serviceProvider) => {
                    if(string.Equals(providerName, Constants.ProviderNames.SQLServer, StringComparison.OrdinalIgnoreCase)) {
                        options.UseSqlServer(connectionString, AnalyticsDbContext.ConfigureSqlServer);
                        return;
                    }

                    if(serviceProvider is not null) {
                        options.UseUmbracoDatabaseProvider(serviceProvider);
                    }
                },
                shareUmbracoConnection: true);

            builder.Services.AddSingleton<AnalyticsEventEndpoint>();
            builder.Services.AddSingleton<IAnalyticsDbContextExecutor, UmbracoAnalyticsDbContextExecutor>();
            builder.Services.AddSingleton<IAnalyticsEventQueue, AnalyticsEventQueue>();
            builder.Services.AddSingleton<IAnalyticsQueryService, AnalyticsQueryService>();
            builder.Services.AddSingleton<IClientIpResolver, ClientIpResolver>();
            builder.Services.AddSingleton<IDailySaltProvider, DailySaltProvider>();
            builder.Services.AddSingleton<ISessionTracker, SessionTracker>();
            builder.Services.AddSingleton<ITrackerScriptProvider, TrackerScriptProvider>();
            builder.Services.AddSingleton<TrackerScriptEndpoint>();
            builder.Services.TryAddSingleton(TimeProvider.System);

            builder.Services.AddHostedService<AnalyticsCleanupBackgroundService>();
            builder.Services.AddHostedService<AnalyticsWriterBackgroundService>();

            builder.Services.Configure<UmbracoPipelineOptions>(options => options.AddFilter(new UmbracoPipelineFilter("ShorthandUmbracoAnalytics") {
                PreMapEndpoints = endpoints => endpoints.MapUmbracoAnalytics()
            }));

            builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, MigrateAnalyticsDatabaseHandler>();

            builder.AddBackOfficeOpenApiDocument(AnalyticsController.ApiName, document => document
                .WithTitle("Shorthand Umbraco Analytics")
                .WithBackOfficeAuthentication());

            return builder;
        }
    }
}
