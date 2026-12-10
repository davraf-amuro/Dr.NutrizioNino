using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Infrastructure.Logging;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Sincronizzazione con l'app Android: pull incrementali (alimenti, ricette, diario dell'utente) e push idempotenti
/// di diario e ricette nuove. L'utente è sempre quello del token del dispositivo, mai un valore del corpo.
/// Le operazioni sono in serie: un solo DbContext per scope.
/// </summary>
public class SyncService(
    DrRepository repository,
    DiaryService diaryService,
    DailySimulationSectionService sectionService,
    RecipeService recipeService,
    IValidator<SyncDiaryChange> diaryChangeValidator,
    IValidator<SyncRecipeCreate> recipeCreateValidator,
    TimeProvider timeProvider,
    ILogger<SyncService> logger)
{
    /// <summary>Elenchi piccoli e sempre completi: sezioni attive, unità, nutrienti, marche.</summary>
    public async Task<SyncLookupsDto> GetLookupsAsync(Guid userId, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);

        // ServerTime preso prima delle letture, meno il margine: una modifica concorrente non sfugge al pull successivo
        var serverTime = PullServerTime();
        // Sezioni attive con l'orario di inizio: il telefono propone la sezione con la stessa regola del server
        var sections = (await sectionService.GetActiveAsync(ct).ConfigureAwait(false))
            .Select(s => new SyncSectionDto(s.Id, s.Name, s.DisplayOrder, s.StartTime))
            .ToList();
        var units = await repository.GetSyncUnitsAsync(ct).ConfigureAwait(false);
        var nutrients = await repository.GetSyncNutrientsAsync(ct).ConfigureAwait(false);
        var brands = await repository.GetSyncBrandsAsync(ct).ConfigureAwait(false);

        logger.LogInformation(
            "Sync lookups served: {Sections} sections, {Units} units, {Nutrients} nutrients, {Brands} brands",
            sections.Count, units.Count, nutrients.Count, brands.Count);
        return new SyncLookupsDto(sections, units, nutrients, brands, serverTime);
    }

    /// <summary>Pagina di alimenti (tutti) modificati dopo <paramref name="since"/>.</summary>
    public async Task<SyncPageDto<SyncFoodDto>> GetFoodsAsync(Guid userId, DateTime? since, int page, SyncCursor? cursor, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);
        var serverTime = PullServerTime();
        var (items, hasMore, nextCursor) = await repository.GetSyncFoodsPageAsync(since, page, cursor, ct: ct).ConfigureAwait(false);
        logger.LogInformation("Sync foods pull: page {Page}, cursor {HasCursor}, {Count} items, hasMore {HasMore}", page, cursor is not null, items.Count, hasMore);
        return new SyncPageDto<SyncFoodDto>(items, page, hasMore, serverTime, nextCursor);
    }

    /// <summary>Pagina di ricette (tutte) modificate dopo <paramref name="since"/>.</summary>
    public async Task<SyncPageDto<SyncRecipeDto>> GetRecipesAsync(Guid userId, DateTime? since, int page, SyncCursor? cursor, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);
        var serverTime = PullServerTime();
        var (items, hasMore, nextCursor) = await repository.GetSyncRecipesPageAsync(since, page, cursor, ct: ct).ConfigureAwait(false);
        logger.LogInformation("Sync recipes pull: page {Page}, cursor {HasCursor}, {Count} items, hasMore {HasMore}", page, cursor is not null, items.Count, hasMore);
        return new SyncPageDto<SyncRecipeDto>(items, page, hasMore, serverTime, nextCursor);
    }

    /// <summary>Pagina di voci di diario dell'utente del token modificate dopo <paramref name="since"/>.</summary>
    public async Task<SyncPageDto<SyncDiaryEntryDto>> GetDiaryAsync(Guid userId, DateTime? since, int page, SyncCursor? cursor, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);
        var serverTime = PullServerTime();
        var (items, hasMore, nextCursor) = await repository.GetSyncDiaryPageAsync(userId, since, page, cursor, ct: ct).ConfigureAwait(false);
        logger.LogInformation("Sync diary pull: page {Page}, cursor {HasCursor}, {Count} items, hasMore {HasMore}", page, cursor is not null, items.Count, hasMore);
        return new SyncPageDto<SyncDiaryEntryDto>(items, page, hasMore, serverTime, nextCursor);
    }

    /// <summary>
    /// Applica le modifiche al diario inviate dal telefono, una per volta e nello stesso ordine; l'esito di ognuna
    /// è indipendente (una voce non valida non ferma le altre). Idempotente sull'id della voce.
    /// </summary>
    public async Task<SyncPushResultDto> PushDiaryAsync(Guid userId, SyncDiaryPushRequest request, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);
        var serverTime = UtcNow();
        var results = new List<SyncItemResultDto>(request.Changes.Count);

        foreach (var change in request.Changes)
        {
            ct.ThrowIfCancellationRequested();
            results.Add(await ApplyDiaryChangeAsync(userId, change, ct).ConfigureAwait(false));
        }

        logger.LogInformation(
            "Sync diary push: {Total} changes, {Created} created, {Updated} updated, {Deleted} deleted, {Unchanged} unchanged, {Rejected} rejected",
            results.Count,
            Count(results, SyncItemStatus.Created),
            Count(results, SyncItemStatus.Updated),
            Count(results, SyncItemStatus.Deleted),
            Count(results, SyncItemStatus.Unchanged),
            Count(results, SyncItemStatus.Rejected));
        return new SyncPushResultDto(results, serverTime);
    }

    /// <summary>
    /// Crea le ricette nuove inviate dal telefono (proprietario = utente del token, nutrienti ricalcolati dal server).
    /// Un id già presente è <c>unchanged</c>: il telefono non sovrascrive mai una ricetta esistente.
    /// </summary>
    public async Task<SyncPushResultDto> PushRecipesAsync(Guid userId, SyncRecipePushRequest request, CancellationToken ct)
    {
        using var _ = LogSubject.Begin(logger, LogSubject.UserIdField, userId);
        var serverTime = UtcNow();
        var results = new List<SyncItemResultDto>(request.Recipes.Count);

        foreach (var recipe in request.Recipes)
        {
            ct.ThrowIfCancellationRequested();
            results.Add(await CreateRecipeAsync(userId, recipe, ct).ConfigureAwait(false));
        }

        logger.LogInformation(
            "Sync recipes push: {Total} recipes, {Created} created, {Unchanged} unchanged, {Rejected} rejected",
            results.Count,
            Count(results, SyncItemStatus.Created),
            Count(results, SyncItemStatus.Unchanged),
            Count(results, SyncItemStatus.Rejected));
        return new SyncPushResultDto(results, serverTime);
    }

    private async Task<SyncItemResultDto> ApplyDiaryChangeAsync(Guid userId, SyncDiaryChange change, CancellationToken ct)
    {
        var validation = diaryChangeValidator.Validate(change);
        if (!validation.IsValid)
        {
            return Rejected(change.Id, DescribeErrors(validation));
        }

        try
        {
            // Lettura tracciata, cancellati inclusi: serve per riesumare e per riconoscere un id già usato
            var existing = await repository.GetDiaryEntryForSyncAsync(change.Id, ct).ConfigureAwait(false);

            if (existing is null)
            {
                // Eliminare ciò che il server non ha mai visto non ha effetto
                if (change.IsDeleted)
                {
                    return new SyncItemResultDto(change.Id, SyncItemStatus.Unchanged, null);
                }

                var newSource = await diaryService.ResolveSourceAsync(change.FoodId, change.RecipeId, change.FoodName, null, provisionalFallback: true, ct).ConfigureAwait(false);
                await diaryService.EnsureRecipeFreshAsync(newSource.RecipeId, ct).ConfigureAwait(false);
                var newQuantity = await diaryService.ResolveQuantityAsync(newSource.FoodId, newSource.RecipeId, change.MeasureId, change.MeasureQuantity, change.Grams, lenientMeasure: true, ct).ConfigureAwait(false);
                var sectionId = await diaryService.ResolveSectionAsync(change.SectionId, change.EatenAt, ct).ConfigureAwait(false);
                var created = new FoodDiaryEntry
                {
                    Id = change.Id,
                    UserId = userId,
                    EatenAt = change.EatenAt,
                    SectionId = sectionId,
                    FoodId = newSource.FoodId,
                    RecipeId = newSource.RecipeId,
                    FoodName = newSource.Name,
                    Source = FoodDiarySource.Android,
                    CreatedAt = UtcNow(),
                };
                DiaryService.ApplyQuantity(created, newQuantity);
                await diaryService.RefreshSnapshotAsync(created, ct).ConfigureAwait(false);
                await repository.AddDiaryEntryAsync(created, ct).ConfigureAwait(false);
                return new SyncItemResultDto(change.Id, SyncItemStatus.Created, null);
            }

            // Id di un altro utente: mai modificabile né rivelabile
            if (existing.UserId != userId)
            {
                logger.LogWarning("Sync diary push rejected: entry {EntryId} belongs to another user", change.Id);
                return Rejected(change.Id, "Entry id already in use.");
            }

            // Vince l'ultima modifica: se il server è più recente (o è un ritentativo già applicato) il pull riallinea il telefono
            var modifiedAt = DateTime.SpecifyKind(change.ModifiedAt.ToUniversalTime(), DateTimeKind.Utc);
            if (modifiedAt < DateTime.SpecifyKind(existing.UpdatedAt, DateTimeKind.Utc))
            {
                return new SyncItemResultDto(change.Id, SyncItemStatus.Unchanged, null);
            }

            if (change.IsDeleted)
            {
                if (existing.IsDeleted)
                {
                    return new SyncItemResultDto(change.Id, SyncItemStatus.Unchanged, null);
                }

                existing.IsDeleted = true;
                await repository.SaveDiaryChangesAsync(ct).ConfigureAwait(false);
                return new SyncItemResultDto(change.Id, SyncItemStatus.Deleted, null);
            }

            // Aggiornamento (anche la riesumazione di una voce cancellata, se il telefono la rimanda più recente).
            // App che non conosce le ricette: invia la voce di ricetta senza FoodId né RecipeId (la vede provvisoria).
            // Il server conserva la ricetta (e il nome) invece di trasformare la voce in provvisoria.
            var keepsRecipe = change.FoodId is null && change.RecipeId is null && change.MeasureId is null && existing.RecipeId is not null;
            var source = keepsRecipe
                ? new DiaryService.ResolvedSource(null, existing.RecipeId, existing.FoodName)
                : await diaryService.ResolveSourceAsync(change.FoodId, change.RecipeId, change.FoodName, null, provisionalFallback: true, ct).ConfigureAwait(false);
            var sourceChanged = source.FoodId != existing.FoodId || source.RecipeId != existing.RecipeId;

            // Ricetta obsoleta: si ricalcola prima di toccare la voce (il ricalcolo salva e svuota il change tracker)
            if (await diaryService.EnsureRecipeFreshAsync(source.RecipeId, ct).ConfigureAwait(false))
            {
                existing = await repository.GetDiaryEntryForSyncAsync(change.Id, ct).ConfigureAwait(false)
                    ?? throw new DiaryException("The diary entry no longer exists.");
            }

            var previousGrams = existing.Grams;

            var quantity = await diaryService.ResolveQuantityAsync(source.FoodId, source.RecipeId, change.MeasureId, change.MeasureQuantity, change.Grams, lenientMeasure: true, ct).ConfigureAwait(false);

            // Senza misura (app che non la conosce, o misura non più valida) contano solo i grammi: se sorgente e grammi
            // sono quelli di prima la misura registrata resta; se cambiano, non descrive più la voce e si azzera.
            var gramsOnly = quantity.MeasureId is null;
            var quantityChanged = gramsOnly
                ? sourceChanged || quantity.Grams != existing.Grams
                : quantity.Grams != existing.Grams || quantity.MeasureId != existing.MeasureId || quantity.MeasureQuantity != existing.MeasureQuantity;
            var needsSnapshot = quantityChanged
                || (existing.NutrientsSnapshotAt is null && (source.FoodId is not null || source.RecipeId is not null));

            existing.EatenAt = change.EatenAt;
            existing.SectionId = await diaryService.ResolveSectionAsync(change.SectionId, change.EatenAt, ct).ConfigureAwait(false);
            existing.FoodId = source.FoodId;
            existing.RecipeId = source.RecipeId;
            existing.FoodName = source.Name;
            if (!gramsOnly)
            {
                DiaryService.ApplyQuantity(existing, quantity);
            }
            else if (quantityChanged)
            {
                DiaryService.ClearMeasure(existing);
                existing.Grams = quantity.Grams;
            }

            existing.IsDeleted = false;
            if (needsSnapshot)
            {
                await diaryService.RefreshSnapshotAsync(existing, ct, previousGrams).ConfigureAwait(false);
            }

            await repository.SaveDiaryChangesAsync(ct).ConfigureAwait(false);
            return new SyncItemResultDto(change.Id, SyncItemStatus.Updated, null);
        }
        catch (DiaryException ex)
        {
            return Rejected(change.Id, ex.Message);
        }
    }

    private async Task<SyncItemResultDto> CreateRecipeAsync(Guid userId, SyncRecipeCreate recipe, CancellationToken ct)
    {
        var validation = recipeCreateValidator.Validate(recipe);
        if (!validation.IsValid)
        {
            return Rejected(recipe.Id, DescribeErrors(validation));
        }

        // Ritentativo: la ricetta con questo id c'è già e non si sovrascrive
        if (await repository.RecipeIdExistsAsync(recipe.Id, ct).ConfigureAwait(false))
        {
            return new SyncItemResultDto(recipe.Id, SyncItemStatus.Unchanged, null);
        }

        var name = recipe.Name.Trim();
        if (await recipeService.IsRecipeNameTakenAsync(name, ct).ConfigureAwait(false))
        {
            return Rejected(recipe.Id, $"A recipe named \"{name}\" already exists.");
        }

        var dto = new CreateRecipeDto(name, recipe.Ingredients.Select(i => new RecipeIngredientDto(i.FoodId, i.QuantityGrams)).ToList());
        var (_, error) = await recipeService.CreateRecipeWithIdAsync(dto, userId, recipe.Id, ct).ConfigureAwait(false);
        return error is null
            ? new SyncItemResultDto(recipe.Id, SyncItemStatus.Created, null)
            : Rejected(recipe.Id, error);
    }

    /// <summary>
    /// ServerTime dei pull: ora UTC meno <see cref="SyncLimits.ServerTimeMarginSeconds"/>.
    /// UpdatedAt è assegnato al SaveChanges, non al commit: una scrittura iniziata prima di serverTime può fare
    /// commit dopo e sfuggire al since successivo. Il margine crea una sovrapposizione di pochi secondi,
    /// innocua perché l'upsert sul telefono è idempotente. Pubblico per il test unitario del margine.
    /// </summary>
    public DateTime PullServerTime() => UtcNow().AddSeconds(-SyncLimits.ServerTimeMarginSeconds);

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static int Count(List<SyncItemResultDto> results, string status) => results.Count(r => r.Status == status);

    private static SyncItemResultDto Rejected(Guid id, string error) => new(id, SyncItemStatus.Rejected, error);

    private static string DescribeErrors(ValidationResult validation) =>
        string.Join(" ", validation.Errors.Values.SelectMany(messages => messages));
}
