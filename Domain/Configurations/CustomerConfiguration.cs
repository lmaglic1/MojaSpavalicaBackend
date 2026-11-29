namespace MojaSpavalica.Domain.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MojaSpavalica.Domain.Models;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(c => c.Email).HasMaxLength(254).IsRequired();
        builder.Property(c => c.FullName).HasMaxLength(150).IsRequired();

        builder.HasIndex(c => c.Email).IsUnique();
    }
}
