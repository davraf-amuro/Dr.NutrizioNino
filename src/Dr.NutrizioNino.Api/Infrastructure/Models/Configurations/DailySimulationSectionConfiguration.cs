using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class DailySimulationSectionConfiguration : IEntityTypeConfiguration<DailySimulationSection>
{
    public void Configure(EntityTypeBuilder<DailySimulationSection> entity)
    {
        entity.HasKey(e => e.Id).HasName("PK_DailySimulationSections");
        entity.ToTable("DailySimulationSections");

        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
        entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
        // Sentinel true: EF omette solo il valore uguale al default del DB; un inserimento con IsActive = false viene inviato
        entity.Property(e => e.IsActive).HasDefaultValue(true).HasSentinel(true);
        entity.Property(e => e.StartTime).HasColumnType("time(0)");

        // Sezioni globali: due sezioni attive non possono avere lo stesso orario di inizio (SectionClock).
        // Indice creato da schema-migrations/2026-12-05_section-start-time-unique.sql
        entity.HasIndex(e => e.StartTime, "UX_DailySimulationSections_StartTime")
            .IsUnique()
            .HasFilter("[StartTime] IS NOT NULL AND [IsActive] = 1");
    }
}
