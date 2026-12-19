using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Database.Configurations;

public class ApiKeyUsageMap : IEntityTypeConfiguration<ApiKeyUsage>
{
    public void Configure(EntityTypeBuilder<ApiKeyUsage> entity)
    {
        entity.ToTable("ApiKeyUsages");

        entity.Property(e => e.Endpoint).IsRequired().HasMaxLength(500);
        entity.Property(e => e.Method).IsRequired().HasMaxLength(32);
        entity.Property(e => e.UserAgent).HasMaxLength(500);
        entity.Property(e => e.IpAddress).HasMaxLength(64);

        entity.HasIndex(e => new { e.ApiKeyId, e.RequestedAt })
            .HasDatabaseName("IX_ApiKeyUsages_ApiKeyId_RequestedAt");
    }
}