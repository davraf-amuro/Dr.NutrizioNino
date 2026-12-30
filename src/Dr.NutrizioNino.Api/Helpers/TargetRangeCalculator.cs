using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Helpers;

/// <summary>
/// Range «corretto» di ogni voce dell'obiettivo, in kcal o grammi (piano 2026-12-30, N5). Calcolo puro.
/// </summary>
public static class TargetRangeCalculator
{
    private const decimal KcalTolerance = 0.10m;

    // Scelta pratica, non uno standard: carboidrati e voci senza un range proprio applicabile
    private const decimal DefaultTolerance = 0.20m;

    // Proteine per chi si allena (posizione ISSN), g per kg di peso ideale
    private const decimal ProteinMinPerKg = 1.6m;
    private const decimal ProteinMaxPerKg = 2.2m;

    // Grassi: quota delle kcal (LARN / EFSA 20–35%)
    private const decimal FatMinKcalShare = 0.20m;
    private const decimal FatMaxKcalShare = 0.35m;
    private const decimal KcalPerFatGram = 9m;

    private const int Decimals = 1;

    /// <summary>Range delle cinque voci; null per le voci senza obiettivo. Le fibre hanno solo il minimo.</summary>
    public static TargetRangesDto Calculate(
        decimal? kcal, decimal? carbsG, decimal? proteinG, decimal? fiberG, decimal? fatG, decimal? idealWeightKg) =>
        new(
            Around(kcal, KcalTolerance),
            Around(carbsG, DefaultTolerance),
            Within(proteinG, idealWeightKg * ProteinMinPerKg, idealWeightKg * ProteinMaxPerKg),
            fiberG is { } fiber ? new TargetRangeDto(fiber, null) : null,
            Within(fatG, kcal * FatMinKcalShare / KcalPerFatGram, kcal * FatMaxKcalShare / KcalPerFatGram));

    /// <summary>Range di riferimento se contiene l'obiettivo, altrimenti tolleranza attorno all'obiettivo.</summary>
    private static TargetRangeDto? Within(decimal? target, decimal? min, decimal? max) =>
        target >= min && target <= max
            ? new TargetRangeDto(Math.Round(min!.Value, Decimals), Math.Round(max!.Value, Decimals))
            : Around(target, DefaultTolerance);

    private static TargetRangeDto? Around(decimal? target, decimal tolerance) =>
        target is { } value
            ? new TargetRangeDto(Math.Round(value * (1 - tolerance), Decimals), Math.Round(value * (1 + tolerance), Decimals))
            : null;
}
