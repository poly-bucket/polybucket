using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Database.Configurations;

public class ApiKeyMap : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> entity)
    {
        entity.ToTable("ApiKeys");

        entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
        entity.Property(e => e.Key).IsRequired().HasMaxLength(128);
        entity.Property(e => e.SecretHash).IsRequired().HasMaxLength(256);
        entity.Property(e => e.Description).HasMaxLength(2000);
        entity.Property(e => e.RevokeReason).HasMaxLength(500);

        entity.HasIndex(e => e.Key).IsUnique().HasDatabaseName("IX_ApiKeys_Key");
        entity.HasIndex(e => e.UserId).HasDatabaseName("IX_ApiKeys_UserId");
    }
}