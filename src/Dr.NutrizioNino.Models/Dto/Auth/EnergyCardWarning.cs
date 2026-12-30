namespace Dr.NutrizioNino.Models.Dto.Auth;

/// <summary>Codici degli avvisi di <see cref="EnergyCardDto.Warnings"/>.</summary>
public static class EnergyCardWarning
{
    /// <summary>Calorie sotto la soglia minima di riferimento.</summary>
    public const string KcalBelowMinimum = "KcalBelowMinimum";

    /// <summary>Il peso ideale è sottopeso per l'altezza: deficit non applicato.</summary>
    public const string IdealWeightUnderweight = "IdealWeightUnderweight";
}
