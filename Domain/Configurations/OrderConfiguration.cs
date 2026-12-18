namespace MojaSpavalica.Domain.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaSpavalica.Domain.Models;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.OrderNumber).HasMaxLength(32).IsRequired();
        builder.Property(o => o.GuideTitleSnapshot).HasMaxLength(150).IsRequired();
        builder.Property(o => o.Currency).HasMaxLength(3).IsRequired();
        builder.Property(o => o.Status).HasMaxLength(20);
        builder.Property(o => o.TermsVersion).HasMaxLength(20).IsRequired();
        builder.Property(o => o.DownloadTokenHash).HasMaxLength(64).IsFixedLength();

        builder.Property(o => o.PendingDownloadToken).HasMaxLength(43);

        builder.Property(o => o.MonriMode).HasMaxLength(10);
        builder.Property(o => o.MonriTransactionId).HasMaxLength(20);

        builder.HasIndex(o => new { o.MonriMode, o.MonriTransactionId }).IsUnique();
        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => o.DownloadTokenHash).IsUnique();
        builder.HasIndex(o => new { o.Status, o.CreatedAt });

        builder.HasOne(o => o.Customer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Guide)
            .WithMany(g => g.Orders)
            .HasForeignKey(o => o.GuideId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Orders_AmountMinor", "\"AmountMinor\" > 0");
            t.HasCheckConstraint("CK_Orders_DownloadCount", "\"DownloadCount\" >= 0 AND \"DownloadCount\" <= \"MaxDownloads\"");
        });
    }
}
