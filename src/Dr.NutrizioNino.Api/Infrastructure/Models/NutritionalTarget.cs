namespace Dr.NutrizioNino.Api.Models;

public class NutritionalTarget
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Primo giorno (locale dell'utente) in cui vale l'obiettivo: una riga per cambio.</summary>
    public DateOnly ValidFrom { get; set; }
    public decimal? KcalTarget { get; set; }
    public decimal? CarbsTarget { get; set; }
    public decimal? ProteinTarget { get; set; }
    public decimal? FiberTarget { get; set; }
    public decimal? FatTarget { get; set; }

    /// <summary>Peso ideale al momento dell'obiettivo: base del range delle proteine.</summary>
    public decimal? IdealWeightKg { get; set; }

    /// <summary>Origine dell'obiettivo: valori in <see cref="NutritionalTargetSource"/>.</summary>
    public string Source { get; set; } = NutritionalTargetSource.Manual;

    /// <summary>Scheda Sciaudone da cui è stato copiato l'obiettivo, null altrimenti.</summary>
    public Guid? SourceCardId { get; set; }

    /// <summary>Scheda energetica da cui è stato copiato l'obiettivo, null altrimenti.</summary>
    public Guid? SourceEnergyCardId { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>Valori ammessi per <see cref="NutritionalTarget.Source"/>.</summary>
public static class NutritionalTargetSource
{
    /// <summary>Obiettivo inserito a mano dall'utente.</summary>
    public const string Manual = "Manual";

    /// <summary>Obiettivo copiato dalla scheda Sciaudone.</summary>
    public const string Card = "Card";

    /// <summary>Obiettivo copiato dalla scheda energetica.</summary>
    public const string Energy = "Energy";
}
