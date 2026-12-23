using System.Globalization;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.DependencyInjection;

namespace Shorthand.UmbracoAnalytics.AppHost.Extensions;

internal static partial class IDistributedApplicationBuilderExtensions {
    // Must match UmbracoAnalytics:TimeZone in the site, since it decides the day each row belongs to
    private const string _seederTimeZone = "Europe/Stockholm";

    public static IDistributedApplicationBuilder AddAnalyticsSeeder(
            this IDistributedApplicationBuilder builder,
            IResourceBuilder<DotnetProjectResource> umbracoProject,
            IResourceBuilder<SqlServerDatabaseResource> sqlDatabase,
            string seederName) {
        // Filled in by the seed command right before it starts the seeder
        string[] seederArguments = [];

        var seeder = builder.AddDotnetProject(seederName, "../../tools/Shorthand.UmbracoAnalytics.Seeder/Shorthand.UmbracoAnalytics.Seeder.csproj")
            .WithExplicitStart()
            .WithParentRelationship(umbracoProject)
            .WithReference(sqlDatabase)
            .WaitFor(umbracoProject)
            .WithEnvironment("ConnectionStrings__umbracoDbDSN", sqlDatabase)
            .WithArgs(context => {
                context.Args.Add("--time-zone");
                context.Args.Add(_seederTimeZone);

                foreach(var argument in seederArguments) {
                    context.Args.Add(argument);
                }
            });

        umbracoProject.WithCommand(
            "seed-analytics",
            "Seed analytics data",
            async context => {
                seederArguments = [
                    "--days", GetIntegerArgument(context, "days", 90),
                    "--pageviews", GetIntegerArgument(context, "pageviews", 30_000),
                    "--clear", GetBooleanArgument(context, "clear")
                ];

                var commandService = context.Services.GetRequiredService<ResourceCommandService>();
                var result = await commandService.ExecuteCommandAsync(seeder.Resource, KnownResourceCommands.StartCommand, context.CancellationToken);
                if(!result.Success) {
                    return result;
                }

                return CommandResults.Success($"The seeder has started, follow its progress in the {seederName} logs.");
            },
            new CommandOptions {
                Description = "Fills the analytics tables with generated page views for the published content, and for made-up pages when there is little of it.",
                IconName = "DatabaseArrowUp",
                UpdateState = context => context.ResourceSnapshot.State?.Text == KnownResourceStates.Running ? ResourceCommandState.Enabled : ResourceCommandState.Disabled,
                Arguments = [
                    new InteractionInput { Name = "days", Label = "Days", Description = "Number of days to generate, ending today.", InputType = InputType.Number, Value = "90", Required = true },
                    new InteractionInput { Name = "pageviews", Label = "Page views", Description = "Approximate total number of page views over all days.", InputType = InputType.Number, Value = "30000", Required = true },
                    new InteractionInput { Name = "clear", Label = "Delete existing data first", InputType = InputType.Boolean, Value = bool.FalseString }
                ]
            });

        return builder;
    }

    private static string GetIntegerArgument(ExecuteCommandContext context, string name, int defaultValue) {
        if(context.Arguments.TryGetByName(name, out var input) && int.TryParse(input.Value, CultureInfo.InvariantCulture, out var value)) {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        return defaultValue.ToString(CultureInfo.InvariantCulture);
    }

    private static string GetBooleanArgument(ExecuteCommandContext context, string name) {
        if(context.Arguments.TryGetByName(name, out var input) && bool.TryParse(input.Value, out var value)) {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        return bool.FalseString;
    }
}
