using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Corpo di POST diary/entries (servizio e web). Il servizio richiede l'id, il web lo genera se manca.
/// Sorgente: <see cref="FoodId"/> oppure <see cref="RecipeId"/> (mai entrambi); nessuna = voce provvisoria con <see cref="FoodName"/>.
/// Quantità: con <see cref="MeasureId"/> + <see cref="MeasureQuantity"/> i grammi li calcola il server
/// (<c>quantità × grammi della misura</c>) e <see cref="Grams"/> è ignorato; senza misura <see cref="Grams"/> è obbligatorio.
/// </summary>
public sealed record DiaryEntryRequest(
    Guid? Id,
    DateTimeOffset EatenAt,
    Guid? FoodId,
    string? FoodName,
    decimal? Grams,
    Guid? SectionId,
    Guid? RecipeId = null,
    Guid? MeasureId = null,
    decimal? MeasureQuantity = null);

/// <summary>Corpo di PUT diary/entries/{id}: i campi assenti restano invariati.</summary>
public sealed record DiaryEntryUpdateRequest(
    Guid? FoodId,
    string? FoodName,
    decimal? Grams,
    Guid? SectionId,
    DateTimeOffset? EatenAt,
    Guid? RecipeId = null,
    Guid? MeasureId = null,
    decimal? MeasureQuantity = null);

/// <summary>
/// Voce del diario. <see cref="Kcal"/> viene dallo snapshot dei nutrienti ed è nullo per le voci provvisorie.
/// <see cref="FoodName"/> è il nome mostrato (alimento o ricetta, alla registrazione). Con una misura:
/// <see cref="MeasureLabel"/> e <see cref="MeasureQuantity"/> (es. "cucchiaio" × 2) accanto ai grammi risolti.
/// </summary>
public sealed record DiaryEntryDto(
    Guid Id,
    DateTimeOffset EatenAt,
    Guid? SectionId,
    string? SectionName,
    Guid? FoodId,
    string FoodName,
    decimal Grams,
    decimal? Kcal,
    Guid? RecipeId,
    Guid? MeasureId,
    string? MeasureLabel,
    decimal? MeasureQuantity);

/// <summary>Esito di POST diary/entries: <see cref="Created"/> falso se l'id esisteva già (richiesta ripetuta).</summary>
public sealed record DiaryEntryCreatedDto(Guid Id, bool Created);

/// <summary>Totale giornaliero di un nutriente.</summary>
public sealed record DiaryTotalDto(Guid NutrientId, string Name, string Unit, decimal Total);

/// <summary>Fabbisogno dell'utente per il confronto con i totali.</summary>
public sealed record DiaryTargetDto(decimal? Kcal, decimal? Carbs, decimal? Protein, decimal? Fiber, decimal? Fat, TargetRangesDto Ranges);

/// <summary>Totali del giorno e fabbisogno (nullo se l'utente non l'ha impostato).</summary>
public sealed record DiaryTotalsDto(DateOnly Day, IList<DiaryTotalDto> Totals, DiaryTargetDto? Target);

/// <summary>Query di GET diary/days: intervallo di giorni (estremi inclusi) della dashboard.</summary>
public sealed record DiaryDaysQuery(DateOnly From, DateOnly To);

/// <summary>
/// Riepilogo di un giorno con voci (GET diary/days). I valori nutrizionali sommano gli snapshot delle voci non cancellate;
/// le voci provvisorie (<see cref="UnresolvedCount"/>) non hanno snapshot, quindi i totali di quel giorno sono sottostimati.
/// <see cref="MealCount"/> = sezioni distinte con almeno una voce (le voci senza sezione contano come una).
/// </summary>
public sealed record DiaryDaySummaryDto(
    DateOnly Day,
    int EntryCount,
    int MealCount,
    int UnresolvedCount,
    decimal Kcal,
    decimal Protein,
    decimal Carbs,
    decimal Fat,
    decimal Fiber,
    decimal Sugars,
    decimal Salt,
    DiaryTargetDto? Target);

/// <summary>Risposta di GET diary/days: giorni con voci (dal più recente, ognuno con il proprio obiettivo) e obiettivo valido oggi.</summary>
public sealed record DiaryDaysDto(IList<DiaryDaySummaryDto> Days, DiaryTargetDto? Target);

/// <summary>Query di GET diary/analysis: da 1 a 8 giorni distinti.</summary>
public sealed record DiaryAnalysisQuery(IList<DateOnly> Days);

/// <summary>Nutriente presente nell'analisi, nell'ordine dell'anagrafica (<see cref="Order"/> = <c>PositionOrder</c>).</summary>
public sealed record DiaryAnalysisNutrientDto(Guid NutrientId, string Name, string Unit, int Order);

/// <summary>Valore di un nutriente (somma degli snapshot).</summary>
public sealed record DiaryNutrientValueDto(Guid NutrientId, decimal Total);

/// <summary>Pasto (sezione) di un giorno; <see cref="SectionId"/> null = voci senza sezione, ordinate per ultime.</summary>
public sealed record DiaryAnalysisSectionDto(Guid? SectionId, string SectionName, int Order, IList<DiaryNutrientValueDto> Values);

/// <summary>Giorno dell'analisi: pasti e totale. Un giorno senza voci ha <see cref="Sections"/> e <see cref="Totals"/> vuoti.</summary>
public sealed record DiaryAnalysisDayDto(
    DateOnly Day,
    int EntryCount,
    int UnresolvedCount,
    IList<DiaryAnalysisSectionDto> Sections,
    IList<DiaryNutrientValueDto> Totals,
    DiaryTargetDto? Target);

/// <summary>Risposta di GET diary/analysis: nutrienti presenti, obiettivo valido oggi e giorni richiesti in ordine cronologico, ognuno con il proprio.</summary>
public sealed record DiaryAnalysisDto(
    IList<DiaryAnalysisNutrientDto> Nutrients,
    DiaryTargetDto? Target,
    IList<DiaryAnalysisDayDto> Days);

/// <summary>Quantità di un nutriente per una voce del diario, dallo snapshot (già riferita ai grammi mangiati).</summary>
public sealed record DiaryEntryNutrientValueDto(Guid EntryId, Guid NutrientId, decimal Quantity);

/// <summary>
/// Risposta di GET diary/day: voci del giorno in ordine di orario, nutrienti presenti negli snapshot (ordine della scheda),
/// valori per voce e fabbisogno. Le voci provvisorie non hanno valori.
/// </summary>
public sealed record DiaryDayDetailDto(
    DateOnly Day,
    IList<DiaryEntryDto> Entries,
    IList<DiaryAnalysisNutrientDto> Nutrients,
    IList<DiaryEntryNutrientValueDto> Values,
    DiaryTargetDto? Target);

/// <summary>Voce di un elenco di scelta con un dettaglio facoltativo (es. la marca di un alimento).</summary>
public sealed record FoodLookupDto(Guid Id, string Name, string? Detail);

/// <summary>Tipi di <see cref="DiaryItemDto.Type"/>.</summary>
public static class DiaryItemType
{
    public const string Food = "food";
    public const string Recipe = "recipe";
}

/// <summary>
/// Voce del selettore unificato del diario (GET diary/items): alimento o ricetta visibile all'utente, con le sue misure
/// e l'ultima misura che l'utente ha usato per quella sorgente (<see cref="LastMeasureId"/>, null se mai usata).
/// <see cref="Detail"/> è la marca per gli alimenti, null per le ricette.
/// </summary>
public sealed record DiaryItemDto(
    string Type,
    Guid Id,
    string Name,
    string? Detail,
    IList<PortionMeasureDto> Measures,
    Guid? LastMeasureId);

/// <summary>Voce di un elenco di scelta semplice (supermercati, sezioni).</summary>
public sealed record NamedLookupDto(Guid Id, string Name);

/// <summary>Errore di dominio del diario: <see cref="StatusCode"/> è il codice HTTP da restituire (400 dati, 409 conflitto).</summary>
public sealed class DiaryException(string message, int statusCode = StatusCodes.Status400BadRequest) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
