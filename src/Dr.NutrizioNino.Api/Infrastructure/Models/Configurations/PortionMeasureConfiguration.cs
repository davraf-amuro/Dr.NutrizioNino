using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class PortionMeasureConfiguration : IEntityTypeConfiguration<PortionMeasure>
{
    /// <summary>Lunghezza massima del nome (colonna PortionMeasures.Name).</summary>
    public const int NameMaxLength = 50;

    public void Configure(EntityTypeBuilder<PortionMeasure> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_PortionMeasures");
        entity.ToTable("PortionMeasures", t =>
        {
            t.HasCheckConstraint("CK_PortionMeasures_Grams", "[Grams] > 0");
            t.HasCheckConstraint("CK_PortionMeasures_Source", "([FoodId] IS NULL AND [RecipeId] IS NOT NULL) OR ([FoodId] IS NOT NULL AND [RecipeId] IS NULL)");
        });

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.Name).IsRequired().HasMaxLength(NameMaxLength);
        entity.Property(e => e.Grams).HasColumnType("decimal(7,2)");
        entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
        entity.Property(e => e.UpdatedAt).HasColumnType("datetime2");

        entity.HasOne(e => e.Food)
            .WithMany(f => f.Measures)
            .HasForeignKey(e => e.FoodId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_PortionMeasures_Food");

        entity.HasOne(e => e.Recipe)
            .WithMany(r => r.Measures)
            .HasForeignKey(e => e.RecipeId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_PortionMeasures_Recipe");

        entity.HasIndex(e => new { e.FoodId, e.Name })
            .IsUnique()
            .HasFilter("[FoodId] IS NOT NULL")
            .HasDatabaseName("UX_PortionMeasures_Food_Name");
        entity.HasIndex(e => new { e.RecipeId, e.Name })
            .IsUnique()
            .HasFilter("[RecipeId] IS NOT NULL")
            .HasDatabaseName("UX_PortionMeasures_Recipe_Name");
    }
}
