using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class EnergyCardConfiguration : IEntityTypeConfiguration<EnergyCard>
{
    private const string Measure = "numeric(5,2)";
    private const string Amount = "decimal(6,1)";

    public void Configure(EntityTypeBuilder<EnergyCard> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_EnergyCards");
        entity.ToTable("EnergyCards", t => t.HasCheckConstraint("CK_EnergyCards_DeficitPct", "DeficitPct BETWEEN 0 AND 25"));

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.WeightKg).HasColumnType(Measure);
        entity.Property(e => e.IdealWeightKg).HasColumnType(Measure);
        entity.Property(e => e.HeightCm).HasColumnType(Measure);
        entity.Property(e => e.Sex).IsRequired().HasMaxLength(1);
        entity.Property(e => e.ActivityCode).IsRequired().HasMaxLength(20);
        entity.Property(e => e.ActivityFactor).HasColumnType("decimal(4,3)");
        entity.Property(e => e.Pace).IsRequired().HasMaxLength(10);
        entity.Property(e => e.BmrKcal).HasColumnType(Amount);
        entity.Property(e => e.TdeeKcal).HasColumnType(Amount);
        entity.Property(e => e.Kcal).HasColumnType(Amount);
        entity.Property(e => e.CarbsG).HasColumnType(Amount);
        entity.Property(e => e.ProteinG).HasColumnType(Amount);
        entity.Property(e => e.FiberG).HasColumnType(Amount);
        entity.Property(e => e.FatG).HasColumnType(Amount);
        entity.Property(e => e.ComputedAt).HasColumnType("datetime2");

        // NoAction: la cancellazione dell'utente passa già da UserProfileEntries (SQL Server error 1785)
        entity.HasOne<ApplicationUser>()
              .WithMany()
              .HasForeignKey(e => e.UserId)
              .OnDelete(DeleteBehavior.NoAction)
              .HasConstraintName("FK_EnergyCards_User");

        entity.HasOne(e => e.ProfileEntry)
              .WithMany()
              .HasForeignKey(e => e.ProfileEntryId)
              .OnDelete(DeleteBehavior.Cascade)
              .HasConstraintName("FK_EnergyCards_ProfileEntry");

        entity.HasIndex(e => new { e.UserId, e.ComputedAt }).HasDatabaseName("IX_EnergyCards_UserId_ComputedAt");
    }
}
