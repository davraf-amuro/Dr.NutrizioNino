namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Scheda energetica calcolata. Stima generica, non una prescrizione; gli avvisi non bloccano nulla.</summary>
public record EnergyCardDto(
    Guid Id,
    DateTime ComputedAt,
    decimal WeightKg,
    decimal IdealWeightKg,
    int AgeYears,
    string ActivityCode,
    decimal ActivityFactor,
    string Pace,
    int DeficitPct,
    decimal BmrKcal,
    decimal TdeeKcal,
    decimal Kcal,
    decimal CarbsG,
    decimal ProteinG,
    decimal FiberG,
    decimal FatG,
    WeightForecastDto? Forecast,
    IReadOnlyList<string> Warnings);
