using Shorthand.UmbracoAnalytics.AppHost.Extensions;

var builder = DistributedApplication.CreateBuilder(args);

var umbraco = builder.AddUmbracoProject("umbraco-analytics-site");

builder
    .AddSqlServer(umbraco, "umbraco-analytics-sql", "umbraco-analytics-sqldb")
    .AddAzureStorage(umbraco, "umbraco-analytics-storage", "umbraco-analytics-media")
    .AddBackofficeExtension(umbraco);

builder.Build().Run();
