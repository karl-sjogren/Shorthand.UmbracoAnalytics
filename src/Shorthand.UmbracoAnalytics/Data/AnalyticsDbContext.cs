using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Shorthand.UmbracoAnalytics.Data;

public class AnalyticsDbContext : DbContext {
    public const string MigrationsHistoryTable = "__ShorthandAnalyticsMigrations";

    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options) {
    }

    public DbSet<AnalyticsSalt> Salts => Set<AnalyticsSalt>();
    public DbSet<AnalyticsSession> Sessions => Set<AnalyticsSession>();
    public DbSet<AnalyticsPageview> Pageviews => Set<AnalyticsPageview>();

    internal static void ConfigureSqlServer(SqlServerDbContextOptionsBuilder sqlServerOptions) =>
        sqlServerOptions.MigrationsHistoryTable(MigrationsHistoryTable);

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AnalyticsDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) {
        // SQLite can't compare or order DateTimeOffset values, storing them as ticks keeps queries translatable
        if(Database.IsSqlite()) {
            configurationBuilder
                .Properties<DateTimeOffset>()
                .HaveConversion<DateTimeOffsetToBinaryConverter>();
        }
    }
}
