namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>Valori calcolati da <see cref="EnergyFormula.Compute"/>; <see cref="DeficitPct"/> è quello davvero applicato.</summary>
public readonly record struct EnergyResult(
    decimal ActivityFactor, int DeficitPct, decimal BmrKcal, decimal TdeeKcal, decimal Kcal,
    decimal CarbsG, decimal ProteinG, decimal FiberG, decimal FatG);
