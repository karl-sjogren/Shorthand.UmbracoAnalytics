using Shorthand.UmbracoAnalytics.AppHost.Extensions;

var builder = DistributedApplication.CreateBuilder(args);

var umbraco19 = builder.AddUmbracoProject("umbraco-analytics-site-19", "Shorthand.UmbracoAnalytics.Site.Umbraco19", umbracoMajorVersion: 19);

// Started from the dashboard when needed, to keep the normal startup fast
var umbraco17 = builder.AddUmbracoProject("umbraco-analytics-site-17", "Shorthand.UmbracoAnalytics.Site.Umbraco17", umbracoMajorVersion: 17)
    .WithExplicitStart();
var umbraco18 = builder.AddUmbracoProject("umbraco-analytics-site-18", "Shorthand.UmbracoAnalytics.Site.Umbraco18", umbracoMajorVersion: 18)
    .WithExplicitStart();

builder.AddUmbracoSqlServer("umbraco-analytics-sql")
    .AddUmbracoDatabase(umbraco19, "umbraco-analytics-sqldb", "umbraco-analytics-seeder-19")
    .AddUmbracoDatabase(umbraco17, "umbraco-analytics-sqldb-17", "umbraco-analytics-seeder-17")
    .AddUmbracoDatabase(umbraco18, "umbraco-analytics-sqldb-18", "umbraco-analytics-seeder-18");

builder.AddUmbracoStorage("umbraco-analytics-storage")
    .AddMediaContainer(umbraco19, "umbraco-analytics-media")
    .AddMediaContainer(umbraco17, "umbraco-analytics-media-17")
    .AddMediaContainer(umbraco18, "umbraco-analytics-media-18");

builder.AddBackofficeExtension(umbraco19, umbraco17, umbraco18);

builder.Build().Run();
