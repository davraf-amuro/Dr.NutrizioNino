using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Models;

public partial class DrNutrizioNinoContext
{
    public virtual DbSet<FoodDiaryEntry>? FoodDiaryEntries { get; set; }
    public virtual DbSet<DiaryDailyTotal>? DiaryDailyTotals { get; set; }
    public virtual DbSet<DiaryEntryNutrient>? DiaryEntryNutrients { get; set; }
    public virtual DbSet<PortionMeasure>? PortionMeasures { get; set; }
}
