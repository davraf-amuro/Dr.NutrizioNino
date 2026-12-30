using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class NutritionalTargetConfiguration : IEntityTypeConfiguration<NutritionalTarget>
{
    public void Configure(EntityTypeBuilder<NutritionalTarget> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_NutritionalTargets");
        entity.ToTable("NutritionalTargets");

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.KcalTarget).HasColumnType("decimal(6,1)");
        entity.Property(e => e.CarbsTarget).HasColumnType("decimal(6,1)");
        entity.Property(e => e.ProteinTarget).HasColumnType("decimal(6,1)");
        entity.Property(e => e.FiberTarget).HasColumnType("decimal(6,1)");
        entity.Property(e => e.FatTarget).HasColumnType("decimal(6,1)");
        entity.Property(e => e.IdealWeightKg).HasColumnType("numeric(5,2)");
        entity.Property(e => e.ValidFrom).HasColumnType("date");
        entity.Property(e => e.Source).IsRequired().HasMaxLength(10).HasDefaultValue(NutritionalTargetSource.Manual);
        entity.Property(e => e.UpdatedAt).HasColumnType("datetime2");

        entity.HasOne<ApplicationUser>()
              .WithMany()
              .HasForeignKey(e => e.UserId)
              .OnDelete(DeleteBehavior.Cascade)
              .HasConstraintName("FK_NutritionalTargets_User");

        // NoAction: SetNull darebbe un secondo percorso di cascata verso AspNetUsers (SQL Server error 1785)
        entity.HasOne<SciaudoneCard>()
              .WithMany()
              .HasForeignKey(e => e.SourceCardId)
              .OnDelete(DeleteBehavior.NoAction)
              .HasConstraintName("FK_NutritionalTargets_SourceCard");

        entity.HasOne<EnergyCard>()
              .WithMany()
              .HasForeignKey(e => e.SourceEnergyCardId)
              .OnDelete(DeleteBehavior.NoAction)
              .HasConstraintName("FK_NutritionalTargets_SourceEnergyCard");

        entity.HasIndex(e => new { e.UserId, e.ValidFrom }).IsUnique().HasDatabaseName("UQ_NutritionalTargets_UserId_ValidFrom");
    }
}
