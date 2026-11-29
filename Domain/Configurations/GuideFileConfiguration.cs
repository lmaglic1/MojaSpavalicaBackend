namespace MojaSpavalica.Domain.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaSpavalica.Domain.Models;

public class GuideFileConfiguration : IEntityTypeConfiguration<GuideFile>
{
    public void Configure(EntityTypeBuilder<GuideFile> builder)
    {
        builder.Property(f => f.FileName).HasMaxLength(255).IsRequired();
        builder.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(f => f.Sha256).HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(f => f.Content).HasColumnType("bytea").IsRequired();

        builder.HasOne(f => f.Guide)
            .WithMany(g => g.Files)
            .HasForeignKey(f => f.GuideId)
            .OnDelete(DeleteBehavior.Cascade);

        // Brzo nalaženje aktivnog (zadnjeg) fajla za vodič.
        builder.HasIndex(f => new { f.GuideId, f.UploadedAt });
    }
}
