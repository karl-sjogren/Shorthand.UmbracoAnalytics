using Aspire.Hosting.Azure;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IDistributedApplicationBuilderExtensions {
    public static IResourceBuilder<AzureStorageResource> AddUmbracoStorage(this IDistributedApplicationBuilder builder, string accountName) =>
        builder
            .AddAzureStorage(accountName)
            .RunAsEmulator(azurite => {
                azurite.WithDataVolume();
                azurite.WithLifetime(ContainerLifetime.Persistent);
            });
}
