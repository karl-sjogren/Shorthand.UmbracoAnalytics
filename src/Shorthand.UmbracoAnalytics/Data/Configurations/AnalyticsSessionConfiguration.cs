using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shorthand.UmbracoAnalytics.Data.Configurations;

internal sealed class AnalyticsSessionConfiguration : IEntityTypeConfiguration<AnalyticsSession> {
    public void Configure(EntityTypeBuilder<AnalyticsSession> builder) {
        builder.ToTable("shorthandAnalyticsSession");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntryPath).HasMaxLength(512).IsRequired();
        builder.Property(x => x.ExitPath).HasMaxLength(512).IsRequired();
        builder.Property(x => x.ReferrerSource).HasMaxLength(256);
        builder.Property(x => x.Country).HasMaxLength(2);
        builder.Property(x => x.Device).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Browser).HasMaxLength(32).IsRequired();
        builder.Property(x => x.OperatingSystem).HasMaxLength(32).IsRequired();

        builder.HasIndex(x => new { x.VisitorHash, x.LastSeenAt });
        builder.HasIndex(x => x.Day);

        builder.HasMany(x => x.Pageviews)
            .WithOne(x => x.Session)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
