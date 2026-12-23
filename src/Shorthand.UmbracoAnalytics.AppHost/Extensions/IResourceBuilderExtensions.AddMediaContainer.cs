using Aspire.Hosting.Azure;
using Aspire.Hosting.Dotnet;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IResourceBuilderExtensions {
    // The name the sites look for, each site has its own container behind it
    private const string _mediaConnectionName = "umbraco-analytics-media";

    public static IResourceBuilder<AzureStorageResource> AddMediaContainer(
            this IResourceBuilder<AzureStorageResource> storage,
            IResourceBuilder<DotnetProjectResource> umbracoProject,
            string containerName) {
        var blobContainer = storage.AddBlobContainer(containerName, blobContainerName: containerName);

        umbracoProject
            .WithReference(blobContainer, _mediaConnectionName)
            .WaitFor(blobContainer);

        return storage;
    }
}
