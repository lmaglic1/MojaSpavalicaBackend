namespace MojaSpavalica.Domain.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaSpavalica.Domain.Models;

public class AdminUserConfiguration : IEntityTypeConfiguration<AdminUser>
{
    public void Configure(EntityTypeBuilder<AdminUser> builder)
    {
        builder.Property(a => a.Email).HasMaxLength(254).IsRequired();
        builder.Property(a => a.PasswordHash).HasMaxLength(500).IsRequired();

        builder.HasIndex(a => a.Email).IsUnique();
    }
}
