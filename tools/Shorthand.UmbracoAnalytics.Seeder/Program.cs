using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shorthand.UmbracoAnalytics.Data;
using Shorthand.UmbracoAnalytics.Seeder;

var switchMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
    ["--connection-string"] = "Seeder:ConnectionString",
    ["--days"] = "Seeder:Days",
    ["--pageviews"] = "Seeder:Pageviews",
    ["--time-zone"] = "Seeder:TimeZone",
    ["--seed"] = "Seeder:RandomSeed",
    ["--clear"] = "Seeder:Clear",
    ["--umbraco-content"] = "Seeder:UseUmbracoContent"
};

var builder = Host.CreateApplicationBuilder();
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddCommandLine(args, switchMappings);

builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

builder.Services
    .AddOptions<SeederOptions>()
    .Bind(builder.Configuration.GetSection(SeederOptions.SectionName))
    .Configure(options => {
        // Fall back to the connection string an Umbraco site uses, so the same user secret works for both
        if(string.IsNullOrWhiteSpace(options.ConnectionString)) {
            options.ConnectionString = builder.Configuration.GetConnectionString("umbracoDbDSN");
        }
    });

builder.Services.AddSingleton<IValidateOptions<SeederOptions>, SeederOptionsValidator>();

builder.Services.AddDbContext<AnalyticsDbContext>((serviceProvider, options) => {
    var seederOptions = serviceProvider.GetRequiredService<IOptions<SeederOptions>>().Value;
    options.UseSqlServer(seederOptions.ConnectionString, sqlServerOptions => sqlServerOptions.MigrationsHistoryTable(AnalyticsDbContext.MigrationsHistoryTable));
});

builder.Services.AddScoped<IAnalyticsSeeder, AnalyticsSeeder>();
builder.Services.AddScoped<IUmbracoPageReader, UmbracoPageReader>();

builder.Services.AddSingleton(TimeProvider.System);

using var host = builder.Build();

using var cancellationTokenSource = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) => {
    eventArgs.Cancel = true;
    cancellationTokenSource.Cancel();
};

try {
    using var scope = host.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<IAnalyticsSeeder>();
    await seeder.SeedAsync(cancellationTokenSource.Token);

    return 0;
} catch(OptionsValidationException exception) {
    await Console.Error.WriteLineAsync(exception.Message);

    return 1;
}
