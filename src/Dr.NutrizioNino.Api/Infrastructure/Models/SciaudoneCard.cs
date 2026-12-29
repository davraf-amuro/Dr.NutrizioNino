namespace Dr.NutrizioNino.Api.Models;

/// <summary>Scheda Sciaudone calcolata da una singola misurazione di profilo (storicizzata).</summary>
public class SciaudoneCard
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Misurazione di profilo da cui la scheda è stata calcolata.</summary>
    public Guid ProfileEntryId { get; set; }

    /// <summary>Peso attuale usato nel calcolo, copiato dalla misurazione.</summary>
    public decimal WeightKg { get; set; }

    /// <summary>Peso ideale dichiarato dall'utente, copiato dalla misurazione.</summary>
    public decimal IdealWeightKg { get; set; }

    /// <summary>Calorie giornaliere per il dimagrimento.</summary>
    public decimal Kcal { get; set; }

    /// <summary>Proteine giornaliere in grammi.</summary>
    public decimal ProteinG { get; set; }

    /// <summary>Grassi giornalieri in grammi.</summary>
    public decimal FatG { get; set; }

    /// <summary>Fibre giornaliere in grammi.</summary>
    public decimal FiberG { get; set; }

    /// <summary>Carboidrati giornalieri in grammi.</summary>
    public decimal CarbsG { get; set; }

    /// <summary>Carboidrati a quota residua (kcal − 4P − 9F) / 4; null sulle schede calcolate prima della versione 2.</summary>
    public decimal? CarbsResidualG { get; set; }

    /// <summary>Versione della formula: 1 solo formula del committente, 2 con la quota residua.</summary>
    public int FormulaVersion { get; set; } = 1;

    public DateTime ComputedAt { get; set; }

    public UserProfileEntry ProfileEntry { get; set; } = null!;
}
