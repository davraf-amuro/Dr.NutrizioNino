namespace Dr.NutrizioNino.Api.Models;

/// <summary>Scheda Sciaudone calcolata da una singola misurazione di profilo (storicizzata).</summary>
public class SciaudoneCard
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Misurazione di profilo da cui la scheda è stata calcolata.</summary>
    public Guid ProfileEntryId { get; set; }

    /// <summary>Peso attuale copiato dalla misurazione: base di kcal e grassi fino alla versione 2, facoltativo dalla 3.</summary>
    public decimal? WeightKg { get; set; }

    /// <summary>Peso ideale dichiarato dall'utente, copiato dalla misurazione: base di tutte le voci dalla versione 3.</summary>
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

    /// <summary>Versione della formula: 1 brief originale, 2 con la quota residua, 3 tutto sul peso ideale.</summary>
    public int FormulaVersion { get; set; } = 1;

    public DateTime ComputedAt { get; set; }

    public UserProfileEntry ProfileEntry { get; set; } = null!;
}
