namespace Dr.NutrizioNino.Api.Models;

// ============================================================================
// Contratto di sincronizzazione con l'app Android (api/v1/sync/*, header X-Device-Key).
// Piano: .ai/plans/2026-12-04-app-android. JSON camelCase (default di ASP.NET Core).
// - Pull: GET con ?since=<UTC ISO 8601>&cursor=<nextCursor della pagina precedente>; restituisce anche le righe
//   cancellate (isDeleted = true). Paginazione keyset: ordine (updatedAt, id), la pagina successiva riparte dopo
//   l'ultima riga ricevuta, quindi una modifica fra due pagine non fa saltare righe. nextCursor è
//   "<updatedAt UTC yyyy-MM-ddTHH:mm:ss.fffffffZ>|<id guid minuscolo>" ed è null quando hasMore = false.
//   Il parametro page (offset) resta accettato per compatibilità, ma è ignorato se c'è il cursore.
//   Il client usa serverTime della PRIMA pagina come prossimo since (serverTime = ora UTC - SyncLimits.ServerTimeMarginSeconds)
//   e chiede le pagine finché hasMore.
// - Push: POST batch idempotenti sull'id generato dal telefono; esito per elemento.
// ============================================================================

/// <summary>Limiti del contratto di sync: dimensione delle pagine di pull e dei batch di push.</summary>
public static class SyncLimits
{
    public const int PageSize = 500;

    /// <summary>
    /// Margine tolto a serverTime nei pull: UpdatedAt è assegnato al SaveChanges, non al commit, quindi una scrittura
    /// iniziata prima di serverTime può fare commit dopo e sfuggire al since successivo. La sovrapposizione di
    /// qualche secondo è innocua perché l'applicazione sul telefono è un upsert idempotente.
    /// </summary>
    public const int ServerTimeMarginSeconds = 5;
    public const int MaxPushBatch = 200;
    public const int RecipeNameMaxLength = 50;
    public const int DiaryFoodNameMaxLength = 100;
    public const int DeviceNameMaxLength = 50;
}

/// <summary>Esiti possibili di un elemento inviato dal telefono.</summary>
public static class SyncItemStatus
{
    public const string Created = "created";
    public const string Updated = "updated";
    public const string Deleted = "deleted";

    /// <summary>Già presente e identico, oppure modifica più vecchia di quella sul server: il pull riallinea il telefono.</summary>
    public const string Unchanged = "unchanged";

    /// <summary>Dati non validi o non ammessi (es. voce di diario di un altro utente): vedi Error.</summary>
    public const string Rejected = "rejected";
}

/// <summary>Pagina di un pull incrementale.</summary>
/// <remarks><c>NextCursor</c>: cursore keyset dell'ultima riga della pagina (vedi <see cref="SyncCursor"/>); null se non c'è altro.</remarks>
public sealed record SyncPageDto<T>(IList<T> Items, int Page, bool HasMore, DateTime ServerTime, string? NextCursor = null);

/// <summary>Valore di un nutriente, riferito alla quantità dell'alimento (di norma 100 g/ml) o al peso della ricetta.</summary>
public sealed record SyncNutrientValueDto(Guid NutrientId, decimal Quantity, Guid UnitOfMeasureId);

/// <summary>Alimento (sola lettura sul telefono). Tutti gli alimenti, anche privati di altri utenti.</summary>
public sealed record SyncFoodDto(
    Guid Id,
    string Name,
    decimal Quantity,
    Guid UnitOfMeasureId,
    Guid? BrandId,
    string? Barcode,
    Guid? OwnerId,
    IList<SyncNutrientValueDto> Nutrients,
    DateTime UpdatedAt,
    bool IsDeleted);

/// <summary>Ingrediente di una ricetta: alimento e grammi.</summary>
public sealed record SyncRecipeIngredientDto(Guid FoodId, decimal QuantityGrams);

/// <summary>Ricetta (tutte, anche di altri utenti). Nutrienti calcolati dal server sul peso della ricetta.</summary>
public sealed record SyncRecipeDto(
    Guid Id,
    string Name,
    decimal WeightGrams,
    Guid UnitOfMeasureId,
    Guid? OwnerId,
    bool IsNutritionStale,
    IList<SyncRecipeIngredientDto> Ingredients,
    IList<SyncNutrientValueDto> Nutrients,
    DateTime UpdatedAt,
    bool IsDeleted);

/// <summary>
/// Voce del diario dell'utente del token. <see cref="FoodName"/> è sempre il nome mostrato (alimento o ricetta): un'app
/// che non conosce <see cref="RecipeId"/> vede la voce di ricetta come provvisoria con il nome giusto. Campi opzionali
/// (<see cref="RecipeId"/>, <see cref="MeasureLabel"/>, <see cref="MeasureQuantity"/>, <see cref="Kcal"/>): null se non applicabili.
/// <see cref="Kcal"/> viene dallo snapshot dei nutrienti (null per le voci provvisorie).
/// </summary>
public sealed record SyncDiaryEntryDto(
    Guid Id,
    DateTimeOffset EatenAt,
    Guid? SectionId,
    Guid? FoodId,
    string FoodName,
    decimal Grams,
    DateTime UpdatedAt,
    bool IsDeleted,
    Guid? RecipeId = null,
    string? MeasureLabel = null,
    decimal? MeasureQuantity = null,
    decimal? Kcal = null);

/// <summary>Unità di misura.</summary>
public sealed record SyncUnitDto(Guid Id, string Name, string Abbreviation);

/// <summary>Nutriente del catalogo, nell'ordine della scheda.</summary>
public sealed record SyncNutrientDto(Guid Id, string Name, Guid? DefaultUnitOfMeasureId, int PositionOrder);

/// <summary>
/// Sezione dei pasti attiva. <see cref="StartTime"/> (JSON "HH:mm:ss", null = mai dedotta) serve al telefono
/// per proporre la sezione con la stessa regola del server (SectionClock): orario più alto &lt;= ora del pasto,
/// altrimenti quello più alto in assoluto (giro di mezzanotte).
/// </summary>
public sealed record SyncSectionDto(Guid Id, string Name, int DisplayOrder, TimeOnly? StartTime);

/// <summary>Elenchi piccoli, sempre completi: sezioni dei pasti, unità, nutrienti, marche.</summary>
public sealed record SyncLookupsDto(
    IList<SyncSectionDto> Sections,
    IList<SyncUnitDto> Units,
    IList<SyncNutrientDto> Nutrients,
    IList<NamedLookupDto> Brands,
    DateTime ServerTime);

/// <summary>
/// Modifica di una voce di diario fatta sul telefono (aggiunta, correzione o eliminazione).
/// <see cref="ModifiedAt"/> (UTC, orologio del telefono) decide l'ultima modifica: se il server ha
/// una versione più recente, l'esito è Unchanged e il pull successivo riallinea il telefono.
/// Senza <see cref="FoodId"/> né <see cref="RecipeId"/> la voce è provvisoria e <see cref="FoodName"/> è obbligatorio.
/// Campi opzionali (JSON assenti = null): <see cref="RecipeId"/> (alternativa a FoodId), <see cref="MeasureId"/> +
/// <see cref="MeasureQuantity"/> (i grammi li calcola il server). Un'app che non li conosce può omettere
/// <see cref="RecipeId"/> su una voce di ricetta già esistente: il server lo conserva. I nutrienti non si inviano mai.
/// </summary>
public sealed record SyncDiaryChange(
    Guid Id,
    DateTimeOffset EatenAt,
    Guid? SectionId,
    Guid? FoodId,
    string? FoodName,
    decimal Grams,
    bool IsDeleted,
    DateTime ModifiedAt,
    Guid? RecipeId = null,
    Guid? MeasureId = null,
    decimal? MeasureQuantity = null);

/// <summary>Corpo di POST sync/diary.</summary>
public sealed record SyncDiaryPushRequest(IList<SyncDiaryChange> Changes);

/// <summary>
/// Ricetta nuova creata sul telefono (anche come copia modificata di una ricetta esistente: il telefono
/// non sovrascrive mai una ricetta del server). Proprietario = utente del token; nutrienti calcolati dal server.
/// </summary>
public sealed record SyncRecipeCreate(Guid Id, string Name, IList<SyncRecipeIngredientDto> Ingredients);

/// <summary>Corpo di POST sync/recipes.</summary>
public sealed record SyncRecipePushRequest(IList<SyncRecipeCreate> Recipes);

/// <summary>Esito di un elemento inviato (Status: valori di <see cref="SyncItemStatus"/>).</summary>
public sealed record SyncItemResultDto(Guid Id, string Status, string? Error);

/// <summary>Risposta dei push: esito per elemento, nello stesso ordine della richiesta.</summary>
public sealed record SyncPushResultDto(IList<SyncItemResultDto> Results, DateTime ServerTime);

/// <summary>Corpo di POST device-tokens: nome leggibile del dispositivo (es. "Pixel di Davide").</summary>
public sealed record CreateDeviceTokenRequest(string Name);

/// <summary>Token appena generato: <see cref="Token"/> in chiaro si mostra solo qui, una volta.</summary>
public sealed record DeviceTokenCreatedDto(Guid Id, string Name, string Token, DateTime CreatedAt);

/// <summary>Dispositivo dell'utente, senza token.</summary>
public sealed record DeviceTokenDto(Guid Id, string Name, DateTime CreatedAt, DateTime? LastUsedAt, DateTime? RevokedAt);
