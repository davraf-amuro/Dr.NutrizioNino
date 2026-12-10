using Dr.NutrizioNino.Api.Infrastructure.Models;
using Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;
using Dr.NutrizioNino.Api.Models.Configurations;
using Microsoft.EntityFrameworkCore;


namespace Dr.NutrizioNino.Api.Models;

public partial class DrNutrizioNinoContext
{
    public virtual DbSet<Recipe>? Recipes { get; set; }
    public virtual DbSet<RecipeNutrient>? RecipeNutrients { get; set; }
    public virtual DbSet<RecipeIngredient>? RecipeIngredients { get; set; }
    public virtual DbSet<RecipeDashboardInfo>? RecipesDashboard { get; set; }
    public virtual DbSet<DeviceToken>? DeviceTokens { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DeviceTokenConfiguration());
        ConfigureSyncTracking(modelBuilder);

        modelBuilder.ApplyConfiguration(new RecipeConfiguration());
        modelBuilder.ApplyConfiguration(new RecipeNutrientConfiguration());
        modelBuilder.ApplyConfiguration(new RecipeIngredientConfiguration());
        modelBuilder.ApplyConfiguration(new SupermarketConfiguration());
        modelBuilder.ApplyConfiguration(new FoodSupermarketConfiguration());
        modelBuilder.ApplyConfiguration(new RecipeDashboardConfiguration());
        modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        modelBuilder.ApplyConfiguration(new FoodCategoryConfiguration());
        modelBuilder.ApplyConfiguration(new DailySimulationConfiguration());
        modelBuilder.ApplyConfiguration(new DailySimulationEntryConfiguration());
        modelBuilder.ApplyConfiguration(new DailySimulationSectionConfiguration());
        modelBuilder.ApplyConfiguration(new DailySimulationEntryNutrientConfiguration());
        modelBuilder.ApplyConfiguration(new UnitConversionConfiguration());
        modelBuilder.ApplyConfiguration(new PortionMeasureConfiguration());
        modelBuilder.ApplyConfiguration(new DiaryEntryNutrientConfiguration());
    }

    /// <summary>
    /// Colonne di sincronizzazione (UpdatedAt, IsDeleted) e filtri globali: le righe cancellate logicamente
    /// spariscono da ogni query; il pull di sync le legge con IgnoreQueryFilters per inviarle come tombstone.
    /// Ingredienti e nutrienti di una ricetta cancellata seguono la ricetta.
    /// </summary>
    private static void ConfigureSyncTracking(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Food>(e =>
        {
            e.Property(f => f.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(f => f.IsDeleted).HasDefaultValue(false);
            e.HasIndex(f => f.UpdatedAt).HasDatabaseName("IX_Foods_UpdatedAt");
            e.HasQueryFilter(f => !f.IsDeleted);
        });

        modelBuilder.Entity<Recipe>(e =>
        {
            e.Property(r => r.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(r => r.IsDeleted).HasDefaultValue(false);
            e.HasIndex(r => r.UpdatedAt).HasDatabaseName("IX_Recipes_UpdatedAt");
            e.HasQueryFilter(r => !r.IsDeleted);
        });

        modelBuilder.Entity<FoodDiaryEntry>(e =>
        {
            e.Property(d => d.UpdatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(d => d.IsDeleted).HasDefaultValue(false);
            e.HasIndex(d => new { d.UserId, d.UpdatedAt }).HasDatabaseName("IX_FoodDiaryEntries_UserId_UpdatedAt");
            e.HasQueryFilter(d => !d.IsDeleted);
        });

        // Figli con navigazione obbligatoria verso un'entità filtrata: stesso filtro, così non restano orfani nelle query
        modelBuilder.Entity<RecipeIngredient>().HasQueryFilter(i => !i.Recipe.IsDeleted);
        modelBuilder.Entity<RecipeNutrient>().HasQueryFilter(n => !n.Recipe.IsDeleted);
        modelBuilder.Entity<DiaryEntryNutrient>().HasQueryFilter(n => !n.Entry.IsDeleted);
    }
}
