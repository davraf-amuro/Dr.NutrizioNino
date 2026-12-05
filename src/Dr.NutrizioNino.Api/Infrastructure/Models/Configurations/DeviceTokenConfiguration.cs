using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

/// <summary>Mappa la tabella DeviceTokens (migration 2026-12-04_android-sync.sql).</summary>
public class DeviceTokenConfiguration : IEntityTypeConfiguration<DeviceToken>
{
    public void Configure(EntityTypeBuilder<DeviceToken> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_DeviceTokens");
        entity.ToTable("DeviceTokens");

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
        entity.Property(e => e.TokenHash).IsRequired().HasColumnType("binary(32)");
        entity.Property(e => e.CreatedAt).HasColumnType("datetime2");
        entity.Property(e => e.LastUsedAt).HasColumnType("datetime2");
        entity.Property(e => e.RevokedAt).HasColumnType("datetime2");

        entity.HasIndex(e => e.TokenHash).IsUnique().HasDatabaseName("UQ_DeviceTokens_TokenHash");
        entity.HasIndex(e => e.UserId).HasDatabaseName("IX_DeviceTokens_UserId");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_DeviceTokens_User");
    }
}
