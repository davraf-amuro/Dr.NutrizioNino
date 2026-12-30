using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Validators;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Diario alimentare: registrazione idempotente delle voci (telefono via servizio, web), correzioni,
/// riconciliazione delle voci provvisorie e totali giornalieri. Le voci hanno un alimento o una ricetta, con quantità
/// in grammi o in misure; i nutrienti sono fotografati alla registrazione (snapshot) con <see cref="ItemNutrientCalculator"/>.
/// Le letture sono in serie: un solo DbContext per scope.
/// </summary>
public class DiaryService(
    DrRepository repository,
    RecipeService recipes,
    DailySimulationSectionService sections,
    NutritionalTargetService targets,
    TimeProvider timeProvider,
    ILogger<DiaryService> logger)
{
    private const int GramsDecimals = ItemNutrientCalculator.GramsDecimals;

    /// <summary>Nome della sezione per le voci senza sezione nell'analisi; ordinate in fondo.</summary>
    private const string NoSectionName = "Senza sezione";
    private const int NoSectionOrder = int.MaxValue;

    private static readonly string[] _summaryNutrientNames =
    [
        FoodDraftCalculator.NutrientNames.Energy,
        FoodDraftCalculator.NutrientNames.Protein,
        FoodDraftCalculator.NutrientNames.Carbohydrates,
        FoodDraftCalculator.NutrientNames.Fat,
        FoodDraftCalculator.NutrientNames.Fibre,
        FoodDraftCalculator.NutrientNames.Sugars,
        FoodDraftCalculator.NutrientNames.Salt,
    ];

    /// <summary>Sorgente risolta di una voce: alimento, ricetta o nessuna (provvisoria) e nome da mostrare.</summary>
    internal readonly record struct ResolvedSource(Guid? FoodId, Guid? RecipeId, string Name);

    /// <summary>Quantità risolta di una voce: grammi e, se in misura, misura, quantità ed etichetta copiata.</summary>
    internal readonly record struct ResolvedQuantity(decimal Grams, Guid? MeasureId, decimal? MeasureQuantity, string? MeasureLabel);

    /// <summary>
    /// Registra una voce. Idempotente sull'id: se esiste già (stesso utente) non scrive nulla e restituisce
    /// <c>Created = false</c>. Un id già usato da un altro utente è un conflitto.
    /// </summary>
    public async Task<DiaryEntryCreatedDto> AddEntryAsync(DiaryEntryRequest request, Guid userId, string source, CancellationToken ct)
    {
        var id = request.Id ?? Guid.NewGuid();

        // Ritentativo dal telefono: la voce c'è già, non si duplica.
        var existing = await repository.FindDiaryEntryAsync(id, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            if (existing.UserId != userId)
            {
                throw new DiaryException("Entry id already in use.", StatusCodes.Status409Conflict);
            }

            return new DiaryEntryCreatedDto(id, Created: false);
        }

        var resolved = await ResolveSourceAsync(request.FoodId, request.RecipeId, request.FoodName, userId, provisionalFallback: false, ct).ConfigureAwait(false);
        await EnsureRecipeFreshAsync(resolved.RecipeId, ct).ConfigureAwait(false);
        var quantity = await ResolveQuantityAsync(resolved.FoodId, resolved.RecipeId, request.MeasureId, request.MeasureQuantity, request.Grams, lenientMeasure: false, ct).ConfigureAwait(false);
        var sectionId = await ResolveSectionAsync(request.SectionId, request.EatenAt, ct).ConfigureAwait(false);

        var entry = new FoodDiaryEntry
        {
            Id = id,
            UserId = userId,
            EatenAt = request.EatenAt,
            SectionId = sectionId,
            FoodId = resolved.FoodId,
            RecipeId = resolved.RecipeId,
            FoodName = resolved.Name,
            Grams = quantity.Grams,
            MeasureId = quantity.MeasureId,
            MeasureQuantity = quantity.MeasureQuantity,
            MeasureLabel = quantity.MeasureLabel,
            Source = source,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };

        await RefreshSnapshotAsync(entry, ct).ConfigureAwait(false);
        await repository.AddDiaryEntryAsync(entry, ct).ConfigureAwait(false);
        logger.LogInformation(
            "Diary entry added: {EntryId} (Source {Source}, FoodId {FoodId}, RecipeId {RecipeId}, provisional {IsProvisional})",
            id, source, resolved.FoodId, resolved.RecipeId, resolved.FoodId is null && resolved.RecipeId is null);
        return new DiaryEntryCreatedDto(id, Created: true);
    }

    /// <summary>
    /// Corregge una voce dell'utente; null se non è sua. Impostare <c>FoodId</c> o <c>RecipeId</c> su una voce provvisoria
    /// la riconcilia: il nome diventa quello della sorgente. Cambiare sorgente, grammi o misura è una nuova registrazione:
    /// lo snapshot dei nutrienti è ricalcolato dalla sorgente; cambiare solo orario o sezione lascia lo snapshot com'è.
    /// Dei grammi passati con una misura vale la misura (calcolata dal server); grammi senza misura azzerano la misura.
    /// </summary>
    public async Task<DiaryEntryDto?> UpdateEntryAsync(Guid id, DiaryEntryUpdateRequest request, Guid userId, CancellationToken ct)
    {
        var entry = await repository.GetDiaryEntryTrackedAsync(id, userId, ct).ConfigureAwait(false);
        if (entry is null)
        {
            return null;
        }

        // Ricetta obsoleta: si ricalcola prima di toccare la voce (il ricalcolo salva e svuota il change tracker)
        var targetRecipeId = request.FoodId is not null ? null : request.RecipeId ?? entry.RecipeId;
        if (await EnsureRecipeFreshAsync(targetRecipeId, ct).ConfigureAwait(false))
        {
            entry = await repository.GetDiaryEntryTrackedAsync(id, userId, ct).ConfigureAwait(false);
            if (entry is null)
            {
                return null;
            }
        }

        var previousGrams = entry.Grams;
        var wasProvisional = entry.FoodId is null && entry.RecipeId is null;
        var recalculate = false;
        var sourceChanged = false;

        if (request.FoodId is not null || request.RecipeId is not null)
        {
            var resolved = await ResolveSourceAsync(request.FoodId, request.RecipeId, null, userId, provisionalFallback: false, ct).ConfigureAwait(false);
            sourceChanged = resolved.FoodId != entry.FoodId || resolved.RecipeId != entry.RecipeId;
            entry.FoodId = resolved.FoodId;
            entry.RecipeId = resolved.RecipeId;
            entry.FoodName = resolved.Name;
            recalculate = true;
        }
        else if (request.FoodName is not null)
        {
            // Il testo libero si corregge solo su una voce provvisoria: una voce con sorgente cambia con foodId o recipeId.
            if (!wasProvisional)
            {
                throw new DiaryException("To change the food of a resolved entry pass foodId or recipeId.");
            }

            entry.FoodName = request.FoodName.Trim();
        }

        if (sourceChanged)
        {
            // La misura vecchia appartiene alla sorgente precedente
            ClearMeasure(entry);
        }

        if (request.MeasureId is not null || request.MeasureQuantity is not null)
        {
            var measureId = request.MeasureId ?? entry.MeasureId
                ?? throw new DiaryException("measureId is required with measureQuantity.");
            var measureQuantity = request.MeasureQuantity ?? entry.MeasureQuantity
                ?? throw new DiaryException("measureQuantity is required with measureId.");
            var quantity = await ResolveQuantityAsync(entry.FoodId, entry.RecipeId, measureId, measureQuantity, null, lenientMeasure: false, ct).ConfigureAwait(false);
            ApplyQuantity(entry, quantity);
            recalculate = true;
        }
        else if (request.Grams is { } grams)
        {
            entry.Grams = Math.Round(grams, GramsDecimals);
            ClearMeasure(entry);
            recalculate = true;
        }

        if (request.EatenAt is { } eatenAt)
        {
            entry.EatenAt = eatenAt;
        }

        if (request.SectionId is { } sectionId)
        {
            entry.SectionId = await ResolveSectionAsync(sectionId, entry.EatenAt, ct).ConfigureAwait(false);
        }

        if (recalculate)
        {
            await RefreshSnapshotAsync(entry, ct, previousGrams).ConfigureAwait(false);
        }

        await repository.SaveDiaryChangesAsync(ct).ConfigureAwait(false);
        logger.LogInformation(
            "Diary entry updated: {EntryId} (reconciled {Reconciled}, snapshot {Recalculated})",
            id, wasProvisional && (entry.FoodId is not null || entry.RecipeId is not null), recalculate);
        return await repository.GetDiaryEntryDtoAsync(id, userId, ct).ConfigureAwait(false);
    }

    public async Task<bool> DeleteEntryAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var deleted = await repository.DeleteDiaryEntryAsync(id, userId, ct).ConfigureAwait(false);
        if (deleted)
        {
            logger.LogInformation("Diary entry deleted: {EntryId}", id);
        }

        return deleted;
    }

    public async Task<IList<DiaryEntryDto>> GetDayAsync(Guid userId, DateOnly day, CancellationToken ct) =>
        await repository.GetDiaryDayAsync(userId, day, ct).ConfigureAwait(false);

    public async Task<IList<DiaryEntryDto>> GetUnresolvedAsync(Guid userId, CancellationToken ct) =>
        await repository.GetUnresolvedDiaryAsync(userId, ct).ConfigureAwait(false);

    /// <summary>Totali del giorno dalla vista e fabbisogno dell'utente (nullo se non impostato).</summary>
    public async Task<DiaryTotalsDto> GetTotalsAsync(Guid userId, DateOnly day, CancellationToken ct)
    {
        var rows = await repository.GetDiaryTotalsAsync(userId, day, ct).ConfigureAwait(false);
        var totals = rows.Select(r => r with { Total = Math.Round(r.Total, FoodDraftCalculator.StoredDecimals) }).ToList();

        return new DiaryTotalsDto(day, totals, await GetTargetAsync(userId, day, ct).ConfigureAwait(false));
    }

    private async Task<DiaryTargetDto?> GetTargetAsync(Guid userId, DateOnly day, CancellationToken ct) =>
        (await GetTargetsAsync(userId, [day], ct).ConfigureAwait(false)).GetValueOrDefault(day);

    /// <summary>Obiettivo valido in ciascun giorno: cambiarlo oggi non tocca il confronto dei giorni passati.</summary>
    private async Task<Dictionary<DateOnly, DiaryTargetDto>> GetTargetsAsync(Guid userId, IReadOnlyCollection<DateOnly> days, CancellationToken ct) =>
        (await targets.GetForDaysAsync(userId, days, ct).ConfigureAwait(false)).ToDictionary(
            t => t.Key,
            t => new DiaryTargetDto(t.Value.KcalTarget, t.Value.CarbsTarget, t.Value.ProteinTarget, t.Value.FiberTarget, t.Value.FatTarget, t.Value.Ranges));

    /// <summary>
    /// Dashboard delle giornate: solo i giorni con voci non cancellate dell'utente, dal più recente, con conteggi e nutrienti chiave
    /// (somma degli snapshot, 0 se assenti) e il fabbisogno. Le voci provvisorie non hanno snapshot: contano in
    /// <c>UnresolvedCount</c> e i totali del loro giorno sono sottostimati.
    /// </summary>
    public async Task<DiaryDaysDto> GetDaySummariesAsync(Guid userId, DiaryDaysQuery query, CancellationToken ct)
    {
        var aggregate = await repository.GetDiaryAggregateAsync(userId, query.From, query.To, null, _summaryNutrientNames, ct).ConfigureAwait(false);

        var sumsByDay = aggregate.Sums
            .GroupBy(s => s.Day)
            .ToDictionary(g => g.Key, g => g.GroupBy(s => s.NutrientName).ToDictionary(n => n.Key, n => n.Sum(s => s.Total)));

        var today = UserDay.Today(timeProvider);
        var targetsByDay = await GetTargetsAsync(userId, [today, .. aggregate.Counts.Select(c => c.Day).Distinct()], ct).ConfigureAwait(false);

        // Una riga per (giorno, sezione): i pasti sono le righe del giorno, la voce senza sezione ne vale una
        var days = aggregate.Counts
            .GroupBy(c => c.Day)
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var totals = sumsByDay.GetValueOrDefault(g.Key) ?? [];
                return new DiaryDaySummaryDto(
                    g.Key,
                    g.Sum(c => c.EntryCount),
                    g.Count(),
                    g.Sum(c => c.UnresolvedCount),
                    Total(totals, FoodDraftCalculator.NutrientNames.Energy),
                    Total(totals, FoodDraftCalculator.NutrientNames.Protein),
                    Total(totals, FoodDraftCalculator.NutrientNames.Carbohydrates),
                    Total(totals, FoodDraftCalculator.NutrientNames.Fat),
                    Total(totals, FoodDraftCalculator.NutrientNames.Fibre),
                    Total(totals, FoodDraftCalculator.NutrientNames.Sugars),
                    Total(totals, FoodDraftCalculator.NutrientNames.Salt),
                    targetsByDay.GetValueOrDefault(g.Key));
            })
            .ToList();

        logger.LogDebug("Diary day summaries: {From}..{To} -> {DayCount} days", query.From, query.To, days.Count);
        return new DiaryDaysDto(days, targetsByDay.GetValueOrDefault(today));
    }

    /// <summary>
    /// Analisi di 1-8 giorni: nutrienti presenti negli snapshot (ordine di scheda), e per ogni giorno richiesto (cronologico,
    /// anche se vuoto) pasti e totale con tutti i nutrienti (0 se assenti). I pasti sono ordinati come nel diario (<c>DisplayOrder</c>);
    /// le voci senza sezione vanno in fondo. Il totale del giorno è la somma dei pasti.
    /// </summary>
    public async Task<DiaryAnalysisDto> GetAnalysisAsync(Guid userId, DiaryAnalysisQuery query, CancellationToken ct)
    {
        var requested = query.Days.Distinct().Order().ToList();
        var aggregate = await repository.GetDiaryAggregateAsync(userId, requested[0], requested[^1], requested, null, ct).ConfigureAwait(false);

        var nutrients = await repository.GetDiaryNutrientInfosAsync(aggregate.Sums.Select(s => s.NutrientId).Distinct().ToList(), ct).ConfigureAwait(false);
        var sectionIds = aggregate.Counts.Where(c => c.SectionId is not null).Select(c => c.SectionId!.Value).Distinct().ToList();
        var sectionInfos = (await repository.GetDiarySectionInfosAsync(sectionIds, ct).ConfigureAwait(false)).ToDictionary(s => s.Id);

        var sums = aggregate.Sums.ToLookup(s => (s.Day, s.SectionId));
        var countsByDay = aggregate.Counts.ToLookup(c => c.Day);

        IList<DiaryNutrientValueDto> Values(IEnumerable<DiarySumRow> rows)
        {
            var byNutrient = rows.GroupBy(r => r.NutrientId).ToDictionary(g => g.Key, g => g.Sum(r => r.Total));
            return nutrients
                .Select(n => new DiaryNutrientValueDto(n.NutrientId, Math.Round(byNutrient.GetValueOrDefault(n.NutrientId), FoodDraftCalculator.StoredDecimals)))
                .ToList();
        }

        var today = UserDay.Today(timeProvider);
        var targetsByDay = await GetTargetsAsync(userId, [today, .. requested], ct).ConfigureAwait(false);

        var days = requested.Select(day =>
        {
            var counts = countsByDay[day].ToList();
            var sections = counts
                .Select(c =>
                {
                    var info = c.SectionId is { } id ? sectionInfos.GetValueOrDefault(id) : null;
                    return new DiaryAnalysisSectionDto(
                        c.SectionId,
                        info?.Name ?? NoSectionName,
                        info?.DisplayOrder ?? NoSectionOrder,
                        Values(sums[(day, c.SectionId)]));
                })
                .OrderBy(s => s.Order).ThenBy(s => s.SectionName)
                .ToList();

            var totals = counts.Count == 0
                ? []
                : Values(counts.SelectMany(c => sums[(day, c.SectionId)]));
            return new DiaryAnalysisDayDto(day, counts.Sum(c => c.EntryCount), counts.Sum(c => c.UnresolvedCount), sections, totals, targetsByDay.GetValueOrDefault(day));
        }).ToList();

        logger.LogDebug("Diary analysis: {DayCount} days requested, {NutrientCount} nutrients", requested.Count, nutrients.Count);
        return new DiaryAnalysisDto(nutrients, targetsByDay.GetValueOrDefault(today), days);
    }

    /// <summary>
    /// Dettaglio del giorno: voci in ordine di orario, nutrienti presenti negli snapshot (ordine di scheda), valori per voce
    /// (4 decimali come gli altri endpoint) e fabbisogno. Le voci provvisorie non hanno valori. Query in serie: un solo
    /// DbContext per scope, non è thread-safe.
    /// </summary>
    public async Task<DiaryDayDetailDto> GetDayDetailAsync(Guid userId, DateOnly day, CancellationToken ct)
    {
        var entries = await repository.GetDiaryDayAsync(userId, day, ct).ConfigureAwait(false);
        var rawValues = await repository.GetDiaryDayValuesAsync(userId, day, ct).ConfigureAwait(false);
        var nutrients = await repository.GetDiaryNutrientInfosAsync(rawValues.Select(v => v.NutrientId).Distinct().ToList(), ct).ConfigureAwait(false);
        var values = rawValues
            .Select(v => v with { Quantity = Math.Round(v.Quantity, FoodDraftCalculator.StoredDecimals) })
            .ToList();

        logger.LogDebug("Diary day detail: {Day} -> {EntryCount} entries, {NutrientCount} nutrients", day, entries.Count, nutrients.Count);
        return new DiaryDayDetailDto(day, entries, nutrients, values, await GetTargetAsync(userId, day, ct).ConfigureAwait(false));
    }

    private static decimal Total(Dictionary<string, decimal> totals, string nutrientName) =>
        Math.Round(totals.GetValueOrDefault(nutrientName), FoodDraftCalculator.StoredDecimals);

    /// <summary>Elenchi di scelta per il telefono: alimenti visibili al proprietario.</summary>
    public async Task<IList<FoodLookupDto>> GetFoodLookupsAsync(Guid ownerId, CancellationToken ct) =>
        await repository.GetFoodLookupsAsync(ownerId, ct).ConfigureAwait(false);

    /// <summary>Sezioni attive in ordine di visualizzazione, per il telefono.</summary>
    public async Task<IList<NamedLookupDto>> GetSectionLookupsAsync(CancellationToken ct) =>
        (await sections.GetActiveAsync(ct).ConfigureAwait(false))
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new NamedLookupDto(s.Id, s.Name))
            .ToList();

    /// <summary>Alimenti e ricette visibili all'utente, con misure e ultima misura usata: il selettore unificato del diario.</summary>
    public async Task<IList<DiaryItemDto>> GetItemsAsync(Guid userId, CancellationToken ct) =>
        await repository.GetDiaryItemsAsync(userId, ct).ConfigureAwait(false);

    /// <summary>
    /// Risolve la sorgente di una voce. Con foodId o recipeId il nome si prende dal DB (la sorgente deve esistere ed essere
    /// visibile a <paramref name="visibleTo"/>; nullo = qualsiasi, come per il telefono); senza, la voce è provvisoria con
    /// il testo libero. Con <paramref name="provisionalFallback"/> una sorgente sparita diventa provvisoria se c'è un nome
    /// digitato (sync); altrimenti è un errore.
    /// </summary>
    internal async Task<ResolvedSource> ResolveSourceAsync(
        Guid? foodId, Guid? recipeId, string? typedName, Guid? visibleTo, bool provisionalFallback, CancellationToken ct)
    {
        var typed = typedName?.Trim();

        if (foodId is { } fid)
        {
            var name = visibleTo is { } userId
                ? await repository.GetVisibleFoodNameAsync(fid, userId, ct).ConfigureAwait(false)
                : await repository.GetFoodNameAsync(fid, ct).ConfigureAwait(false);
            if (name is not null)
            {
                return new ResolvedSource(fid, null, name);
            }

            return provisionalFallback && !string.IsNullOrEmpty(typed)
                ? new ResolvedSource(null, null, typed)
                : throw new DiaryException($"Food {fid} not found.");
        }

        if (recipeId is { } rid)
        {
            var name = await repository.GetVisibleRecipeNameAsync(rid, visibleTo, ct).ConfigureAwait(false);
            if (name is not null)
            {
                return new ResolvedSource(null, rid, name);
            }

            return provisionalFallback && !string.IsNullOrEmpty(typed)
                ? new ResolvedSource(null, null, typed)
                : throw new DiaryException($"Recipe {rid} not found.");
        }

        return new ResolvedSource(null, null, typed!);
    }

    /// <summary>
    /// Risolve la quantità di una voce. Con una misura: la misura deve appartenere alla sorgente e i grammi sono
    /// <c>quantità × grammi della misura</c>, calcolati qui (i grammi inviati dal client sono ignorati). Senza misura servono i grammi.
    /// Con <paramref name="lenientMeasure"/> (sync) una misura non più valida ricade sui grammi inviati invece di respingere la voce.
    /// </summary>
    internal async Task<ResolvedQuantity> ResolveQuantityAsync(
        Guid? foodId, Guid? recipeId, Guid? measureId, decimal? measureQuantity, decimal? grams, bool lenientMeasure, CancellationToken ct)
    {
        if (measureId is { } mid)
        {
            var quantity = measureQuantity ?? throw new DiaryException("measureQuantity is required with measureId.");
            var measure = await repository.GetMeasureAsync(mid, ct).ConfigureAwait(false);
            var belongs = measure is not null
                && ((foodId is { } f && measure.FoodId == f) || (recipeId is { } r && measure.RecipeId == r));

            if (belongs)
            {
                var resolved = ItemNutrientCalculator.GramsFromMeasure(quantity, measure!.Grams);
                if (resolved <= 0 || resolved > MeasureLimits.MaxGrams)
                {
                    throw new DiaryException($"The measure resolves to {resolved} g: grams must be greater than 0 and at most {MeasureLimits.MaxGrams:0}.");
                }

                return new ResolvedQuantity(resolved, mid, quantity, measure.Name);
            }

            if (!lenientMeasure)
            {
                throw new DiaryException(measure is null
                    ? $"Measure {mid} not found."
                    : $"Measure {mid} does not belong to the food or recipe of the entry.");
            }
        }

        var typedGrams = grams ?? throw new DiaryException("grams is required when no measure is given.");
        var rounded = Math.Round(typedGrams, GramsDecimals);

        // Stessi limiti del validatore: nel ripiego della sync i grammi non sono passati dal validatore (con una misura
        // vengono ignorati), quindi un valore fuori limite violerebbe il vincolo del DB e farebbe fallire il batch
        if (rounded <= 0 || rounded > MeasureLimits.MaxGrams)
        {
            throw new DiaryException($"grams must be greater than 0 and at most {MeasureLimits.MaxGrams:0}.");
        }

        return new ResolvedQuantity(rounded, null, null, null);
    }

    internal static void ApplyQuantity(FoodDiaryEntry entry, ResolvedQuantity quantity)
    {
        entry.Grams = quantity.Grams;
        entry.MeasureId = quantity.MeasureId;
        entry.MeasureQuantity = quantity.MeasureQuantity;
        entry.MeasureLabel = quantity.MeasureLabel;
    }

    internal static void ClearMeasure(FoodDiaryEntry entry)
    {
        entry.MeasureId = null;
        entry.MeasureQuantity = null;
        entry.MeasureLabel = null;
    }

    /// <summary>
    /// Se la ricetta ha i nutrienti obsoleti li ricalcola e salva (il change tracker viene svuotato). Va chiamato PRIMA di
    /// modificare la voce: true = ricalcolata, chi ha entità tracciate deve rileggerle.
    /// </summary>
    internal async Task<bool> EnsureRecipeFreshAsync(Guid? recipeId, CancellationToken ct)
    {
        if (recipeId is not { } id)
        {
            return false;
        }

        var source = await repository.GetRecipeNutrientSourceAsync(id, ct).ConfigureAwait(false);
        if (source is not { IsStale: true })
        {
            return false;
        }

        await recipes.RecalculateRecipeAsync(id, ct).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Fotografa i nutrienti della voce dalla sorgente corrente per i grammi correnti (alimento: <c>valore × g / quantità</c>;
    /// ricetta: <c>valore × g / peso effettivo</c>; la ricetta obsoleta va ricalcolata prima con <see cref="EnsureRecipeFreshAsync"/>).
    /// Voce provvisoria (nessuna sorgente) e senza snapshot: non tocca nulla, lo avrà alla riconciliazione.
    /// Voce senza più sorgente ma con snapshot: lo snapshot è scalato in proporzione ai grammi
    /// (<c>nuovo = vecchio × nuoviGrammi / vecchiGrammi</c>, 4 decimali); <paramref name="previousGrams"/> sono i grammi prima della modifica.
    /// Non salva.
    /// </summary>
    internal async Task RefreshSnapshotAsync(FoodDiaryEntry entry, CancellationToken ct, decimal? previousGrams = null)
    {
        ItemNutrientSource? source = null;
        if (entry.FoodId is { } foodId)
        {
            source = await repository.GetFoodNutrientSourceAsync(foodId, ct).ConfigureAwait(false);
        }
        else if (entry.RecipeId is { } recipeId)
        {
            source = await repository.GetRecipeNutrientSourceAsync(recipeId, ct).ConfigureAwait(false);
        }
        else if (entry.NutrientsSnapshotAt is null)
        {
            return;
        }

        if (source is null)
        {
            // Sorgente sparita: con uno snapshot lo si scala, senza non c'è nulla da calcolare
            if (entry.NutrientsSnapshotAt is null)
            {
                throw new DiaryException("The food or recipe of the entry no longer exists.");
            }

            await ScaleSnapshotAsync(entry, previousGrams, ct).ConfigureAwait(false);
            return;
        }

        var values = ItemNutrientCalculator.Calculate(source.Values, source.ReferenceQuantity, entry.Grams);
        await repository.SetDiarySnapshotAsync(entry, values, timeProvider.GetUtcNow().UtcDateTime, ct).ConfigureAwait(false);
    }

    private async Task ScaleSnapshotAsync(FoodDiaryEntry entry, decimal? previousGrams, CancellationToken ct)
    {
        if (previousGrams is not { } before || before == entry.Grams)
        {
            return;
        }

        if (before <= 0)
        {
            throw new DiaryException("The previous grams of the entry are not valid: cannot rescale its nutrients.");
        }

        await repository.ScaleDiarySnapshotAsync(entry.Id, entry.Grams / before, ct).ConfigureAwait(false);
    }

    // Sezione esplicita: deve esistere. Altrimenti si deduce dall'ora locale (offset del dispositivo) con gli orari
    // di inizio delle sezioni attive (SectionClock); nessuna sezione con orario → voce senza sezione.
    internal async Task<Guid?> ResolveSectionAsync(Guid? sectionId, DateTimeOffset eatenAt, CancellationToken ct)
    {
        if (sectionId is { } id)
        {
            return await repository.DiarySectionExistsAsync(id, ct).ConfigureAwait(false)
                ? id
                : throw new DiaryException($"Section {id} not found.");
        }

        var active = await sections.GetActiveAsync(ct).ConfigureAwait(false);
        return SectionClock.Pick(active, TimeOnly.FromDateTime(eatenAt.DateTime))?.Id;
    }
}
