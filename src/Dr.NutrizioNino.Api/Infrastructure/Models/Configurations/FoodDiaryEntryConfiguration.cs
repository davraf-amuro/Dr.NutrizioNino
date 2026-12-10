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
        entity.Property(e => e.MeasureQuantity).HasColumnType("decimal(6,2)");
        entity.Property(e => e.MeasureLabel).HasMaxLength(PortionMeasureConfiguration.NameMaxLength);
        entity.Property(e => e.NutrientsSnapshotAt).HasColumnType("datetime2");

        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_FoodDiaryEntries_FoodOrRecipe", "NOT ([FoodId] IS NOT NULL AND [RecipeId] IS NOT NULL)");
            t.HasCheckConstraint("CK_FoodDiaryEntries_Measure", "([MeasureId] IS NULL AND [MeasureQuantity] IS NULL) OR [MeasureQuantity] > 0");
        });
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

        entity.HasOne(e => e.Recipe)
            .WithMany()
            .HasForeignKey(e => e.RecipeId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_FoodDiaryEntries_Recipe");

        // Nessun ON DELETE SET NULL: SQL Server rifiuta i percorsi a cascata multipli (Foods -> PortionMeasures -> voce).
        // Prima di cancellare una misura il servizio azzera MeasureId delle voci che la usano.
        entity.HasOne(e => e.Measure)
            .WithMany()
            .HasForeignKey(e => e.MeasureId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_FoodDiaryEntries_Measure");

        // Indici filtrati come nella migrazione (2026-12-10_portion-measures-diary-snapshot.sql)
        entity.HasIndex(e => e.RecipeId)
            .HasFilter("[RecipeId] IS NOT NULL")
            .HasDatabaseName("IX_FoodDiaryEntries_RecipeId");
        entity.HasIndex(e => e.MeasureId)
            .HasFilter("[MeasureId] IS NOT NULL")
            .HasDatabaseName("IX_FoodDiaryEntries_MeasureId");

        entity.HasIndex(e => new { e.UserId, e.EatenAt })
            .IncludeProperties(e => new { e.FoodId, e.Grams, e.SectionId })
            .HasDatabaseName("IX_FoodDiaryEntries_UserId_EatenAt");
    }
}
