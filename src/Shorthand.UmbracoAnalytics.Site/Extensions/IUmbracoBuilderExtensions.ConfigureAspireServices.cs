using Azure.Storage.Blobs;
using Umbraco.StorageProviders.AzureBlob.IO;

namespace Shorthand.UmbracoAnalytics.Site.Extensions;

public static partial class IUmbracoBuilderExtensions {
    extension(IUmbracoBuilder builder) {
        public IUmbracoBuilder ConfigureAspireServices(IHostApplicationBuilder hostApplicationBuilder) {
            if(Environment.GetEnvironmentVariable("RUNNING_ASPIRE") != bool.TrueString) {
                return builder;
            }

            // Store media in the blob container provided by Aspire
            builder
                .AddAzureBlobMediaFileSystem<BlobContainerClient>((options, blobContainerClient) => options.UseBlobContainerClient(blobContainerClient))
                .AddAzureBlobImageSharpCache();

            hostApplicationBuilder.AddAzureBlobContainerClient("umbraco-analytics-media");

            return builder;
        }
    }
}
