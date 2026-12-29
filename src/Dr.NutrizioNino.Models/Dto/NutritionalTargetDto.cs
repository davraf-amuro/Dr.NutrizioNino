namespace Dr.NutrizioNino.Models.Dto;

/// <summary>
/// Obiettivo nutrizionale giornaliero dell'utente (valore corrente, nessuno storico).
/// <c>Source</c>: "Manual" se inserito a mano, "Card" se copiato dalla scheda <c>SourceCardId</c>.
/// </summary>
public record NutritionalTargetDto(
    decimal? KcalTarget,
    decimal? CarbsTarget,
    decimal? ProteinTarget,
    decimal? FatTarget,
    DateTime UpdatedAt,
    string Source,
    Guid? SourceCardId
);

/// <summary>Richiesta di impostazione del fabbisogno: ogni campo è opzionale, ma se fornito deve essere &gt; 0.</summary>
public record SetNutritionalTargetDto(
    decimal? KcalTarget,
    decimal? CarbsTarget,
    decimal? ProteinTarget,
    decimal? FatTarget
);
