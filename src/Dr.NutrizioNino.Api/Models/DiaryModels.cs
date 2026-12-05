namespace Dr.NutrizioNino.Api.Models;

/// <summary>Corpo di POST diary/entries (servizio e web). Il servizio richiede l'id, il web lo genera se manca.</summary>
public sealed record DiaryEntryRequest(
    Guid? Id,
    DateTimeOffset EatenAt,
    Guid? FoodId,
    string? FoodName,
    decimal Grams,
    Guid? SectionId);

/// <summary>Corpo di PUT diary/entries/{id}: i campi assenti restano invariati.</summary>
public sealed record DiaryEntryUpdateRequest(
    Guid? FoodId,
    string? FoodName,
    decimal? Grams,
    Guid? SectionId,
    DateTimeOffset? EatenAt);

/// <summary>Voce del diario. <see cref="Kcal"/> è nullo per le voci provvisorie (alimento non ancora nel DB).</summary>
public sealed record DiaryEntryDto(
    Guid Id,
    DateTimeOffset EatenAt,
    Guid? SectionId,
    string? SectionName,
    Guid? FoodId,
    string FoodName,
    decimal Grams,
    decimal? Kcal);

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

/// <summary>Voce di un elenco di scelta semplice (supermercati, sezioni).</summary>
public sealed record NamedLookupDto(Guid Id, string Name);

/// <summary>Errore di dominio del diario: <see cref="StatusCode"/> è il codice HTTP da restituire (400 dati, 409 conflitto).</summary>
public sealed class DiaryException(string message, int statusCode = StatusCodes.Status400BadRequest) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
