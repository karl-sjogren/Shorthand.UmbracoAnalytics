using Aspire.Hosting.Dotnet;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IResourceBuilderExtensions {
    public static IResourceBuilder<SqlServerServerResource> AddUmbracoDatabase(
            this IResourceBuilder<SqlServerServerResource> sqlServer,
            IResourceBuilder<DotnetProjectResource> umbracoProject,
            string databaseName,
            string seederName) {
        var sqlDatabase = sqlServer
            .AddDatabase(databaseName);

        umbracoProject
            .WithReference(sqlDatabase)
            .WaitFor(sqlDatabase)
            .WithEnvironment("ConnectionStrings__umbracoDbDSN", sqlDatabase);

        sqlServer.ApplicationBuilder.AddAnalyticsSeeder(umbracoProject, sqlDatabase, seederName);

        return sqlServer;
    }
}
