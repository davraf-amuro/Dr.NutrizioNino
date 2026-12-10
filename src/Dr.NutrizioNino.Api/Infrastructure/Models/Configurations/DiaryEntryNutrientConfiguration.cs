using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class DiaryEntryNutrientConfiguration : IEntityTypeConfiguration<DiaryEntryNutrient>
{
    public void Configure(EntityTypeBuilder<DiaryEntryNutrient> entity)
    {
        entity.HasKey(e => new { e.EntryId, e.NutrientId }).HasName("PK_DiaryEntryNutrients");
        entity.ToTable("DiaryEntryNutrients");

        entity.Property(e => e.Quantity).HasColumnType("decimal(12,4)");

        entity.HasOne(e => e.Entry)
            .WithMany(d => d.Nutrients)
            .HasForeignKey(e => e.EntryId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_DiaryEntryNutrients_Entry");

        entity.HasOne(e => e.Nutrient)
            .WithMany()
            .HasForeignKey(e => e.NutrientId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_DiaryEntryNutrients_Nutrient");
    }
}
