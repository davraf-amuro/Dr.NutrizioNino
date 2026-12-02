using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class FoodIssueConfiguration : IEntityTypeConfiguration<FoodIssue>
{
    public void Configure(EntityTypeBuilder<FoodIssue> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_FoodIssues");
        entity.ToTable("FoodIssues");

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.Code).IsRequired().HasMaxLength(40);
        entity.Property(e => e.Message).IsRequired().HasMaxLength(400);
        entity.Property(e => e.Severity).IsRequired().HasMaxLength(10);
        entity.Property(e => e.Source).IsRequired().HasMaxLength(20);
        entity.Property(e => e.CreatedAt).HasColumnType("datetime2");
        entity.Property(e => e.ResolvedAt).HasColumnType("datetime2");
        entity.Property(e => e.ResolvedBy).HasMaxLength(100);

        entity.HasOne(e => e.Food)
            .WithMany()
            .HasForeignKey(e => e.FoodId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_FoodIssues_Food");

        entity.HasOne(e => e.Nutrient)
            .WithMany()
            .HasForeignKey(e => e.NutrientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_FoodIssues_Nutrient");

        entity.HasIndex(e => new { e.FoodId, e.Code, e.NutrientId })
            .IsUnique()
            .HasFilter("[ResolvedAt] IS NULL")
            .HasDatabaseName("UQ_FoodIssues_Open");

        entity.HasIndex(e => e.BatchId)
            .HasFilter("[BatchId] IS NOT NULL")
            .HasDatabaseName("IX_FoodIssues_BatchId");
    }
}
