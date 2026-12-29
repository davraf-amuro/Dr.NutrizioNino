namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>
/// Scheda Sciaudone calcolata da una misurazione di profilo. Stima generica, non una prescrizione.
/// I rapporti in g/kg e la quota dei grassi sono informativi; gli avvisi non bloccano nulla.
/// </summary>
public record SciaudoneCardDto(
    Guid Id,
    Guid ProfileEntryId,
    DateTime ComputedAt,
    decimal? WeightKg,
    decimal IdealWeightKg,
    decimal Kcal,
    decimal ProteinG,
    decimal FatG,
    decimal FiberG,
    decimal CarbsG,
    decimal? CarbsResidualG,
    int FormulaVersion,
    decimal? CarbsGPerKg,
    decimal? FatGPerKg,
    decimal? FatKcalShare,
    IReadOnlyList<string> Warnings
);

/// <summary>Codici degli avvisi non bloccanti della scheda (<see cref="SciaudoneCardDto.Warnings"/>).</summary>
public static class SciaudoneCardWarning
{
    /// <summary>I grassi coprono meno della quota minima delle calorie.</summary>
    public const string FatBelowKcalShare = "FatBelowKcalShare";

    /// <summary>I grassi sono sotto il minimo di grammi per kg di peso.</summary>
    public const string FatBelowGramsPerKg = "FatBelowGramsPerKg";

    /// <summary>Le calorie della scheda sono sotto la soglia minima di riferimento.</summary>
    public const string KcalBelowMinimum = "KcalBelowMinimum";
}
