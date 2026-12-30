namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>Stima dell'intervallo di date in cui si raggiunge il peso ideale. Mai un giorno esatto.</summary>
public static class WeightForecast
{
    /// <summary>Energia media di un kg di peso corporeo perso.</summary>
    public const decimal KcalPerKg = 7700m;

    /// <summary>Margine sull'estremo lontano: il dispendio cala insieme al peso.</summary>
    public const decimal SlowdownMargin = 0.30m;

    /// <summary>Estremi dell'intervallo, null in mantenimento (nessun deficit o peso già raggiunto).</summary>
    public static (DateOnly Earliest, DateOnly Latest)? Estimate(
        decimal weightKg, decimal idealWeightKg, decimal tdeeKcal, decimal kcal, DateOnly start)
    {
        var dailyDeficit = tdeeKcal - kcal;
        if (weightKg <= idealWeightKg || dailyDeficit <= 0)
        {
            return null;
        }

        var days = (weightKg - idealWeightKg) * KcalPerKg / dailyDeficit;
        return (start.AddDays((int)Math.Ceiling(days)), start.AddDays((int)Math.Ceiling(days * (1 + SlowdownMargin))));
    }
}
