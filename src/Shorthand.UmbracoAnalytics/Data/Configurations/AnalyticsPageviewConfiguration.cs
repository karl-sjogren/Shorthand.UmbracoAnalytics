using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shorthand.UmbracoAnalytics.Data.Configurations;

internal sealed class AnalyticsPageviewConfiguration : IEntityTypeConfiguration<AnalyticsPageview> {
    public void Configure(EntityTypeBuilder<AnalyticsPageview> builder) {
        builder.ToTable("shorthandAnalyticsPageview");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Path).HasMaxLength(512).IsRequired();

        builder.HasIndex(x => new { x.Day, x.VisitorHash });
        builder.HasIndex(x => new { x.ContentKey, x.Day });
        builder.HasIndex(x => new { x.Path, x.Day });
        builder.HasIndex(x => new { x.SessionId, x.Timestamp });
    }
}
