using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dr.NutrizioNino.Api.Infrastructure.Models.Configurations;

public class DiaryDailyTotalConfiguration : IEntityTypeConfiguration<DiaryDailyTotal>
{
    public void Configure(EntityTypeBuilder<DiaryDailyTotal> entity)
    {
        entity.HasNoKey();
        entity.ToView("vw_DiaryDailyTotals");

        entity.Property(e => e.Day).HasColumnType("date");
        entity.Property(e => e.Total).HasColumnType("decimal(38,11)");
    }
}
