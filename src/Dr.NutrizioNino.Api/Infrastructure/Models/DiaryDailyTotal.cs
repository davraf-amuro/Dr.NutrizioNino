namespace Dr.NutrizioNino.Api.Models;

/// <summary>Riga della vista vw_DiaryDailyTotals: totale giornaliero di un nutriente nel diario.</summary>
public class DiaryDailyTotal
{
    public Guid UserId { get; set; }
    public DateOnly Day { get; set; }
    public Guid NutrientId { get; set; }
    public decimal? Total { get; set; }
}
