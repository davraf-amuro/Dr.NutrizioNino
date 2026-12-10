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
public sealed record DiaryTargetDto(decimal? Kcal, decimal? Carbs, decimal? Protein, decimal? Fat);

/// <summary>Totali del giorno e fabbisogno (nullo se l'utente non l'ha impostato).</summary>
public sealed record DiaryTotalsDto(DateOnly Day, IList<DiaryTotalDto> Totals, DiaryTargetDto? Target);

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
