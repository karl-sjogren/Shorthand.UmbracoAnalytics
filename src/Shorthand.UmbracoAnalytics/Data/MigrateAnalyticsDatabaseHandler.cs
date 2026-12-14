using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Shorthand.UmbracoAnalytics.Data;

internal sealed class MigrateAnalyticsDatabaseHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification> {
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<MigrateAnalyticsDatabaseHandler> _logger;

    public MigrateAnalyticsDatabaseHandler(IServiceScopeFactory serviceScopeFactory, ILogger<MigrateAnalyticsDatabaseHandler> logger) {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken) {
        if(notification.RuntimeLevel != RuntimeLevel.Run) {
            return;
        }

        using var scope = _serviceScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();

        if(!context.Database.IsSqlServer()) {
            _logger.LogWarning("Analytics tables are only created automatically on SQL Server, the current provider is {ProviderName}.", context.Database.ProviderName);
            return;
        }

        var pendingMigrations = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if(pendingMigrations.Count == 0) {
            return;
        }

        _logger.LogInformation("Applying {MigrationCount} analytics database migrations.", pendingMigrations.Count);
        await context.Database.MigrateAsync(cancellationToken);
    }
}
