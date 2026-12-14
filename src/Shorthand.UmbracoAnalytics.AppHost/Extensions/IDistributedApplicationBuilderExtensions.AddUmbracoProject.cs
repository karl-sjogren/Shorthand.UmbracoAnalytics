using Aspire.Hosting.Dotnet;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IDistributedApplicationBuilderExtensions {
    public static IResourceBuilder<DotnetProjectResource> AddUmbracoProject(this IDistributedApplicationBuilder builder, string projectName) {
        var project = builder.AddDotnetProject(projectName, "../Shorthand.UmbracoAnalytics.Site/Shorthand.UmbracoAnalytics.Site.csproj")
            .WithExternalHttpEndpoints()
            .WithEnvironment("Umbraco__CMS__Unattended__InstallUnattended", bool.TrueString)
            .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserName", "analytics")
            .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserEmail", "analytics@example.com")
            .WithEnvironment("Umbraco__CMS__Unattended__UnattendedUserPassword", "password123!")
            .WithEnvironment("RUNNING_ASPIRE", bool.TrueString);

        if(builder.ExecutionContext.IsRunMode) {
            project
                .WithUrlForEndpoint("http", u => u.DisplayLocation = UrlDisplayLocation.DetailsOnly)
                .WithUrlForEndpoint("https", _ => new() { Url = "/umbraco", DisplayText = "Umbraco Backoffice" });
        }

        return project;
    }
}
