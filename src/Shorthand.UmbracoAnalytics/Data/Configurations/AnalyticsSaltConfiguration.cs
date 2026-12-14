using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shorthand.UmbracoAnalytics.Data.Configurations;

internal sealed class AnalyticsSaltConfiguration : IEntityTypeConfiguration<AnalyticsSalt> {
    public void Configure(EntityTypeBuilder<AnalyticsSalt> builder) {
        builder.ToTable("shorthandAnalyticsSalt");
        builder.HasKey(x => x.Day);

        builder.Property(x => x.Value)
            .HasMaxLength(32)
            .IsRequired();
    }
}
