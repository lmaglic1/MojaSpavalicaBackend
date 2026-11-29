namespace MojaSpavalica.Domain.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaSpavalica.Domain.Models;

public class GuideConfiguration : IEntityTypeConfiguration<Guide>
{
    public void Configure(EntityTypeBuilder<Guide> builder)
    {
        builder.Property(g => g.Title).HasMaxLength(150).IsRequired();
        builder.Property(g => g.ShortDescription).HasMaxLength(1000).IsRequired();
        builder.Property(g => g.Currency).HasMaxLength(3).IsRequired();

        builder.ToTable(t => t.HasCheckConstraint("CK_Guides_PriceMinor", "\"PriceMinor\" > 0"));
    }
}
