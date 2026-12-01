using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class FoodDiaryEntryConfiguration : IEntityTypeConfiguration<FoodDiaryEntry>
{
    public void Configure(EntityTypeBuilder<FoodDiaryEntry> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_FoodDiaryEntries");
        entity.ToTable("FoodDiaryEntries");

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.EatenAt).HasColumnType("datetimeoffset(0)");
        entity.Property(e => e.FoodName).IsRequired().HasMaxLength(100);
        entity.Property(e => e.Grams).HasColumnType("decimal(7,1)");
        entity.Property(e => e.Source).IsRequired().HasMaxLength(20);
        entity.Property(e => e.CreatedAt).HasColumnType("datetime2");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_FoodDiaryEntries_User");

        entity.HasOne(e => e.Section)
            .WithMany()
            .HasForeignKey(e => e.SectionId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_FoodDiaryEntries_Section");

        entity.HasOne(e => e.Food)
            .WithMany()
            .HasForeignKey(e => e.FoodId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_FoodDiaryEntries_Food");

        entity.HasIndex(e => new { e.UserId, e.EatenAt })
            .IncludeProperties(e => new { e.FoodId, e.Grams, e.SectionId })
            .HasDatabaseName("IX_FoodDiaryEntries_UserId_EatenAt");
    }
}
