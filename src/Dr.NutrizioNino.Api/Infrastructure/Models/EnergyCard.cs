namespace Dr.NutrizioNino.Api.Models;

/// <summary>Scheda energetica: dati di partenza e risultati congelati al momento del calcolo (storicizzata).</summary>
public class EnergyCard
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Misurazione di partenza; più schede possono condividerla (cambio di ritmo).</summary>
    public Guid ProfileEntryId { get; set; }

    public decimal WeightKg { get; set; }
    public decimal IdealWeightKg { get; set; }
    public decimal HeightCm { get; set; }

    /// <summary>"M" o "F"</summary>
    public string Sex { get; set; } = null!;
    public int AgeYears { get; set; }

    /// <summary>sedentario | moderato | attivo | molto_attivo, allenamenti inclusi.</summary>
    public string ActivityCode { get; set; } = null!;
    public decimal ActivityFactor { get; set; }

    /// <summary>Ritmo scelto: valori in <see cref="EnergyPace"/>.</summary>
    public string Pace { get; set; } = EnergyPace.Standard;

    /// <summary>Deficit applicato in percentuale; 0 in mantenimento, qualunque sia il ritmo scelto.</summary>
    public int DeficitPct { get; set; }

    public decimal BmrKcal { get; set; }
    public decimal TdeeKcal { get; set; }
    public decimal Kcal { get; set; }
    public decimal CarbsG { get; set; }
    public decimal ProteinG { get; set; }
    public decimal FiberG { get; set; }
    public decimal FatG { get; set; }
    public int FormulaVersion { get; set; }
    public DateTime ComputedAt { get; set; }

    public UserProfileEntry ProfileEntry { get; set; } = null!;
}
