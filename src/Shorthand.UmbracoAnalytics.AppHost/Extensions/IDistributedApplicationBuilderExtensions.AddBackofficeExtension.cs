using Aspire.Hosting.Dotnet;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IDistributedApplicationBuilderExtensions {
    public static IDistributedApplicationBuilder AddBackofficeExtension(
            this IDistributedApplicationBuilder builder,
            IResourceBuilder<DotnetProjectResource> umbracoProject) {
        if(!builder.ExecutionContext.IsRunMode) {
            return builder;
        }

        var backofficeExtension = builder
            .AddJavaScriptApp("umbraco-analytics-backoffice-extension", "../Shorthand.UmbracoAnalytics/Client", runScriptName: "watch")
            .WithYarn();

        umbracoProject
            .WaitFor(backofficeExtension);

        return builder;
    }
}
