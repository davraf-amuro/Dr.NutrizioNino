namespace Dr.NutrizioNino.Api.Models;

public class NutritionalTarget
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal? KcalTarget { get; set; }
    public decimal? CarbsTarget { get; set; }
    public decimal? ProteinTarget { get; set; }
    public decimal? FatTarget { get; set; }

    /// <summary>Origine dell'obiettivo: valori in <see cref="NutritionalTargetSource"/>.</summary>
    public string Source { get; set; } = NutritionalTargetSource.Manual;

    /// <summary>Scheda Sciaudone da cui è stato copiato l'obiettivo, null se inserito a mano.</summary>
    public Guid? SourceCardId { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>Valori ammessi per <see cref="NutritionalTarget.Source"/>.</summary>
public static class NutritionalTargetSource
{
    /// <summary>Obiettivo inserito a mano dall'utente.</summary>
    public const string Manual = "Manual";

    /// <summary>Obiettivo copiato dalla scheda Sciaudone.</summary>
    public const string Card = "Card";
}
