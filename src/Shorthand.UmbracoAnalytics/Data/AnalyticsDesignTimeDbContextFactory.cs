using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Shorthand.UmbracoAnalytics.Data;

/// <summary>
/// Used by <c>dotnet ef migrations add</c>. The connection string is never opened when generating migrations.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class AnalyticsDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AnalyticsDbContext> {
    public AnalyticsDbContext CreateDbContext(string[] args) {
        var options = new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseSqlServer("Server=localhost;Database=ShorthandAnalyticsDesignTime;Integrated Security=true;TrustServerCertificate=true", AnalyticsDbContext.ConfigureSqlServer)
            .Options;

        return new AnalyticsDbContext(options);
    }
}
