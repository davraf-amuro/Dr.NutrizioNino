namespace Dr.NutrizioNino.Models.Dto;

/// <summary>
/// Obiettivo nutrizionale giornaliero dell'utente, valido dal giorno <c>ValidFrom</c>.
/// <c>Source</c>: "Manual" se inserito a mano, "Card" se copiato dalla scheda Sciaudone <c>SourceCardId</c>,
/// "Energy" se copiato dalla scheda energetica <c>SourceEnergyCardId</c>.
/// </summary>
public record NutritionalTargetDto(
    decimal? KcalTarget,
    decimal? CarbsTarget,
    decimal? ProteinTarget,
    decimal? FiberTarget,
    decimal? FatTarget,
    DateOnly ValidFrom,
    DateTime UpdatedAt,
    string Source,
    Guid? SourceCardId,
    Guid? SourceEnergyCardId,
    TargetRangesDto Ranges
);

/// <summary>Richiesta di impostazione del fabbisogno: ogni campo è opzionale, ma se fornito deve essere &gt; 0.</summary>
public record SetNutritionalTargetDto(
    decimal? KcalTarget,
    decimal? CarbsTarget,
    decimal? ProteinTarget,
    decimal? FiberTarget,
    decimal? FatTarget
);
