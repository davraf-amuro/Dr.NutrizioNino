using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    /// <summary>
    /// Voce di diario per id (anche di altri utenti e anche cancellata: serve a riconoscere un id già usato,
    /// la chiave primaria resta occupata), senza tracciamento.
    /// </summary>
    public async Task<FoodDiaryEntry?> FindDiaryEntryAsync(Guid id, CancellationToken ct = default) =>
        await drContext.FoodDiaryEntries!
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            .ConfigureAwait(false);

    /// <summary>Voce di diario dell'utente, tracciata per poterla modificare; null se non è sua.</summary>
    public async Task<FoodDiaryEntry?> GetDiaryEntryTrackedAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        await drContext.FoodDiaryEntries!
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId, ct)
            .ConfigureAwait(false);

    public async Task AddDiaryEntryAsync(FoodDiaryEntry entry, CancellationToken ct = default)
    {
        drContext.FoodDiaryEntries!.Add(entry);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Salva le modifiche alle voci già tracciate (correzioni e riconciliazione).</summary>
    public async Task SaveDiaryChangesAsync(CancellationToken ct = default) =>
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);

    /// <summary>Elimina (logicamente) la voce dell'utente; false se non esiste o non è sua.</summary>
    public async Task<bool> DeleteDiaryEntryAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var record = await drContext.FoodDiaryEntries!
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId, ct)
            .ConfigureAwait(false);
        if (record is null)
        {
            return false;
        }

        // Cancellazione logica: il telefono la riceve come tombstone al pull del diario
        record.IsDeleted = true;
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Nome dell'alimento se esiste ed è visibile all'utente (senza proprietario, oppure suo); altrimenti null.
    /// </summary>
    public async Task<string?> GetVisibleFoodNameAsync(Guid foodId, Guid userId, CancellationToken ct = default) =>
        await drContext.Foods!
            .AsNoTracking()
            .Where(f => f.Id == foodId && (f.OwnerId == null || f.OwnerId == userId))
            .Select(f => f.Name)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    public async Task<bool> DiarySectionExistsAsync(Guid sectionId, CancellationToken ct = default) =>
        await drContext.DailySimulationSections!.AsNoTracking().AnyAsync(s => s.Id == sectionId, ct).ConfigureAwait(false);

    /// <summary>Voci del giorno (data locale di EatenAt, cioè con l'offset registrato) dell'utente, in ordine di orario.</summary>
    public async Task<IList<DiaryEntryDto>> GetDiaryDayAsync(Guid userId, DateOnly day, CancellationToken ct = default)
    {
        var start = day.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);

        // EatenAt.DateTime è la parte "locale" del datetimeoffset: lo stesso giorno che usa la vista dei totali.
        var rows = await DiaryEntryProjection(
                drContext.FoodDiaryEntries!.AsNoTracking()
                    .Where(e => e.UserId == userId && e.EatenAt.DateTime >= start && e.EatenAt.DateTime < end)
                    .OrderBy(e => e.EatenAt))
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return rows;
    }

    /// <summary>Voci provvisorie (né alimento né ricetta nel DB) dell'utente, dalla più vecchia.</summary>
    public async Task<IList<DiaryEntryDto>> GetUnresolvedDiaryAsync(Guid userId, CancellationToken ct = default) =>
        await DiaryEntryProjection(
                drContext.FoodDiaryEntries!.AsNoTracking()
                    .Where(e => e.UserId == userId && e.FoodId == null && e.RecipeId == null)
                    .OrderBy(e => e.EatenAt))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Voce dell'utente nel formato di elenco, per la risposta di una modifica.</summary>
    public async Task<DiaryEntryDto?> GetDiaryEntryDtoAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        await DiaryEntryProjection(
                drContext.FoodDiaryEntries!.AsNoTracking()
                    .Where(e => e.Id == id && e.UserId == userId))
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Totali del giorno per nutriente dalla vista vw_DiaryDailyTotals, nell'ordine della scheda, solo valori &gt; 0.</summary>
    public async Task<IList<DiaryTotalDto>> GetDiaryTotalsAsync(Guid userId, DateOnly day, CancellationToken ct = default) =>
        await (from t in drContext.DiaryDailyTotals!.AsNoTracking()
               join n in drContext.Nutrients! on t.NutrientId equals n.Id
               where t.UserId == userId && t.Day == day && t.Total > 0
               orderby n.PositionOrder
               select new DiaryTotalDto(
                   n.Id,
                   n.Name,
                   n.DefaultUnitOfMeasure != null ? n.DefaultUnitOfMeasure.Abbreviation : string.Empty,
                   t.Total!.Value))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Aggregati del diario dell'utente per giorno e sezione, per la dashboard e l'analisi (voci non cancellate, giorno locale di
    /// <c>EatenAt</c> come <c>vw_DiaryDailyTotals</c>): conteggi delle voci e somma degli snapshot per nutriente. Due query
    /// raggruppate nel DB, nessun N+1. <paramref name="onlyDays"/> restringe ai giorni indicati (altrimenti tutto l'intervallo
    /// <paramref name="from"/>-<paramref name="to"/>, estremi inclusi); <paramref name="nutrientNames"/> restringe ai nutrienti per nome.
    /// </summary>
    public async Task<DiaryAggregate> GetDiaryAggregateAsync(
        Guid userId, DateOnly from, DateOnly to, IReadOnlyCollection<DateOnly>? onlyDays, IReadOnlyCollection<string>? nutrientNames, CancellationToken ct = default)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var days = onlyDays?.Select(d => d.ToDateTime(TimeOnly.MinValue)).ToList();

        // Query base (non eseguita): voci dell'utente nell'intervallo, ristrette ai giorni scelti se indicati
        var entries = drContext.FoodDiaryEntries!.AsNoTracking()
            .Where(e => e.UserId == userId && e.EatenAt.DateTime >= start && e.EatenAt.DateTime < end);
        if (days is not null)
        {
            entries = entries.Where(e => days.Contains(e.EatenAt.DateTime.Date));
        }

        // Query 1: voci e voci provvisorie per (giorno, sezione), anche quelle senza snapshot
        var counts = await entries
            .GroupBy(e => new { Day = e.EatenAt.DateTime.Date, e.SectionId })
            .Select(g => new
            {
                g.Key.Day,
                g.Key.SectionId,
                EntryCount = g.Count(),
                UnresolvedCount = g.Count(e => e.FoodId == null && e.RecipeId == null),
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Query base degli snapshot (non eseguita): una riga per voce e nutriente, ristretta ai nutrienti richiesti se indicati
        var snapshots = entries
            .SelectMany(e => e.Nutrients, (e, n) => new { e.EatenAt, e.SectionId, n.NutrientId, n.Quantity, NutrientName = n.Nutrient.Name });
        if (nutrientNames is not null)
        {
            snapshots = snapshots.Where(x => nutrientNames.Contains(x.NutrientName));
        }

        // Query 2: somma degli snapshot per (giorno, sezione, nutriente)
        var sums = await snapshots
            .GroupBy(x => new { Day = x.EatenAt.DateTime.Date, x.SectionId, x.NutrientId, x.NutrientName })
            .Select(g => new { g.Key.Day, g.Key.SectionId, g.Key.NutrientId, g.Key.NutrientName, Total = g.Sum(x => x.Quantity) })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new DiaryAggregate(
            counts.Select(c => new DiaryCountRow(DateOnly.FromDateTime(c.Day), c.SectionId, c.EntryCount, c.UnresolvedCount)).ToList(),
            sums.Select(x => new DiarySumRow(DateOnly.FromDateTime(x.Day), x.SectionId, x.NutrientId, x.NutrientName, x.Total)).ToList());
    }

    /// <summary>Nome, unità di default (abbreviazione) e ordine di scheda (<c>PositionOrder</c>) dei nutrienti indicati.</summary>
    public async Task<IList<DiaryAnalysisNutrientDto>> GetDiaryNutrientInfosAsync(IReadOnlyCollection<Guid> nutrientIds, CancellationToken ct = default) =>
        await drContext.Nutrients!.AsNoTracking()
            .Where(n => nutrientIds.Contains(n.Id))
            .OrderBy(n => n.PositionOrder).ThenBy(n => n.Name)
            .Select(n => new DiaryAnalysisNutrientDto(
                n.Id,
                n.Name,
                n.DefaultUnitOfMeasure != null ? n.DefaultUnitOfMeasure.Abbreviation : string.Empty,
                n.PositionOrder))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Valori snapshot (<c>DiaryEntryNutrients</c>) delle voci non cancellate dell'utente nel giorno locale di <c>EatenAt</c>
    /// (stesso filtro di <see cref="GetDiaryDayAsync"/>): una riga per voce e nutriente. Le voci provvisorie non ne hanno.
    /// </summary>
    public async Task<IList<DiaryEntryNutrientValueDto>> GetDiaryDayValuesAsync(Guid userId, DateOnly day, CancellationToken ct = default)
    {
        var start = day.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);

        // Voci del giorno dell'utente (il filtro globale esclude le cancellate); un join per leggere gli snapshot, una sola query
        return await drContext.FoodDiaryEntries!.AsNoTracking()
            .Where(e => e.UserId == userId && e.EatenAt.DateTime >= start && e.EatenAt.DateTime < end)
            .SelectMany(e => e.Nutrients, (e, n) => new DiaryEntryNutrientValueDto(e.Id, n.NutrientId, n.Quantity))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    /// <summary>Nome e ordine di visualizzazione (<c>DisplayOrder</c>, lo stesso del diario) delle sezioni indicate, anche non attive.</summary>
    public async Task<IList<DiarySectionInfo>> GetDiarySectionInfosAsync(IReadOnlyCollection<Guid> sectionIds, CancellationToken ct = default) =>
        await drContext.DailySimulationSections!.AsNoTracking()
            .Where(s => sectionIds.Contains(s.Id))
            .Select(s => new DiarySectionInfo(s.Id, s.Name, s.DisplayOrder))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Alimenti visibili al proprietario (senza proprietario, oppure suoi), con la marca come dettaglio.</summary>
    public async Task<IList<FoodLookupDto>> GetFoodLookupsAsync(Guid ownerId, CancellationToken ct = default) =>
        await drContext.Foods!
            .AsNoTracking()
            .Where(f => f.OwnerId == null || f.OwnerId == ownerId)
            .OrderBy(f => f.Name)
            .Select(f => new FoodLookupDto(f.Id, f.Name, f.Brand != null ? f.Brand.Name : null))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    // Proiezione comune delle voci: le kcal vengono dallo snapshot dei nutrienti (riga "Energia"), già riferito ai grammi
    // mangiati. Nulle per le voci provvisorie, che non hanno snapshot.
    private IQueryable<DiaryEntryDto> DiaryEntryProjection(IQueryable<FoodDiaryEntry> entries) =>
        entries.Select(e => new DiaryEntryDto(
            e.Id,
            e.EatenAt,
            e.SectionId,
            e.Section != null ? e.Section.Name : null,
            e.FoodId,
            e.FoodName,
            e.Grams,
            e.Nutrients
                .Where(n => n.Nutrient.Name == FoodDraftCalculator.NutrientNames.Energy)
                .Select(n => (decimal?)n.Quantity)
                .FirstOrDefault(),
            e.RecipeId,
            e.MeasureId,
            e.MeasureLabel,
            e.MeasureQuantity));

    /// <summary>
    /// Nome della ricetta se esiste ed è visibile (senza proprietario, oppure dell'utente; con <paramref name="userId"/> nullo
    /// qualsiasi ricetta, come per il telefono); altrimenti null.
    /// </summary>
    public async Task<string?> GetVisibleRecipeNameAsync(Guid recipeId, Guid? userId, CancellationToken ct = default) =>
        await drContext.Recipes!
            .AsNoTracking()
            .Where(r => r.Id == recipeId && (userId == null || r.OwnerId == null || r.OwnerId == userId))
            .Select(r => r.Name)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Valori dei nutrienti dell'alimento e quantità di riferimento (<c>Foods.Quantity</c>); null se non esiste.</summary>
    public async Task<ItemNutrientSource?> GetFoodNutrientSourceAsync(Guid foodId, CancellationToken ct = default)
    {
        var food = await drContext.Foods!.AsNoTracking()
            .Where(f => f.Id == foodId)
            .Select(f => new { f.Quantity, Values = f.FoodsNutrients.Select(n => new NutrientAmount(n.NutrientId, n.Quantity)).ToList() })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        return food is null ? null : new ItemNutrientSource(food.Quantity, false, food.Values);
    }

    /// <summary>
    /// Valori dei nutrienti della ricetta (totali) e peso effettivo di riferimento (<c>WeightGrams</c>: peso cotto se presente);
    /// <c>IsStale</c> indica che vanno ricalcolati prima dell'uso. Null se non esiste.
    /// </summary>
    public async Task<ItemNutrientSource?> GetRecipeNutrientSourceAsync(Guid recipeId, CancellationToken ct = default)
    {
        var recipe = await drContext.Recipes!.AsNoTracking()
            .Where(r => r.Id == recipeId)
            .Select(r => new { r.WeightGrams, r.IsNutritionStale, Values = r.RecipeNutrients.Select(n => new NutrientAmount(n.NutrientId, n.Quantity)).ToList() })
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        return recipe is null ? null : new ItemNutrientSource(recipe.WeightGrams, recipe.IsNutritionStale, recipe.Values);
    }

    /// <summary>
    /// Sostituisce lo snapshot della voce con <paramref name="values"/> (vuoto = nessuno snapshot) e aggiorna
    /// <c>NutrientsSnapshotAt</c>. Voce nuova: i nutrienti seguono l'inserimento. Voce esistente: righe aggiornate,
    /// aggiunte o rimosse nello stesso SaveChanges (nessun conflitto di chiave). Non salva.
    /// </summary>
    public async Task SetDiarySnapshotAsync(FoodDiaryEntry entry, IReadOnlyList<NutrientAmount> values, DateTime? snapshotAt, CancellationToken ct = default)
    {
        entry.NutrientsSnapshotAt = values.Count == 0 ? null : snapshotAt;

        var existing = drContext.Entry(entry).State == EntityState.Added
            ? []
            : await drContext.DiaryEntryNutrients!.IgnoreQueryFilters()
                .Where(n => n.EntryId == entry.Id)
                .ToListAsync(ct)
                .ConfigureAwait(false);

        var byNutrient = values.ToDictionary(v => v.NutrientId);
        foreach (var row in existing)
        {
            if (byNutrient.TryGetValue(row.NutrientId, out var value))
            {
                row.Quantity = value.Quantity;
                byNutrient.Remove(row.NutrientId);
            }
            else
            {
                drContext.DiaryEntryNutrients!.Remove(row);
            }
        }

        foreach (var value in byNutrient.Values)
        {
            drContext.DiaryEntryNutrients!.Add(new DiaryEntryNutrient { EntryId = entry.Id, NutrientId = value.NutrientId, Quantity = value.Quantity });
        }
    }

    // Decimali della colonna DiaryEntryNutrients.Quantity, decimal(12,4)
    private const int SnapshotScaleDecimals = 4;

    /// <summary>
    /// Moltiplica per <paramref name="factor"/> i nutrienti dello snapshot della voce (4 decimali), per una voce senza più
    /// sorgente. Le righe sono tracciate: le salva il SaveChanges della voce.
    /// </summary>
    public async Task ScaleDiarySnapshotAsync(Guid entryId, decimal factor, CancellationToken ct = default)
    {
        var rows = await drContext.DiaryEntryNutrients!.IgnoreQueryFilters()
            .Where(n => n.EntryId == entryId)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        foreach (var row in rows)
        {
            row.Quantity = Math.Round(row.Quantity * factor, SnapshotScaleDecimals);
        }
    }

    /// <summary>Nome di una ricetta (non cancellata) di chiunque; null se non esiste. Serve alla sincronizzazione.</summary>
    public async Task<string?> GetRecipeNameAsync(Guid recipeId, CancellationToken ct = default) =>
        await GetVisibleRecipeNameAsync(recipeId, null, ct).ConfigureAwait(false);

    /// <summary>
    /// Elenco unificato per il selettore del diario: alimenti visibili (senza proprietario, oppure dell'utente) e ricette visibili,
    /// ciascuno con le sue misure e l'ultima misura usata dall'utente. Quattro query aggregate, nessun N+1.
    /// </summary>
    public async Task<IList<DiaryItemDto>> GetDiaryItemsAsync(Guid userId, CancellationToken ct = default)
    {
        var foods = await drContext.Foods!.AsNoTracking()
            .Where(f => f.OwnerId == null || f.OwnerId == userId)
            .OrderBy(f => f.Name)
            .Select(f => new { f.Id, f.Name, Detail = f.Brand != null ? f.Brand.Name : null })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var recipes = await drContext.Recipes!.AsNoTracking()
            .Where(r => r.OwnerId == null || r.OwnerId == userId)
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var measures = await drContext.PortionMeasures!.AsNoTracking()
            .OrderBy(m => m.DisplayOrder).ThenBy(m => m.Name)
            .Select(m => new { m.FoodId, m.RecipeId, Dto = new PortionMeasureDto(m.Id, m.Name, m.Grams, m.DisplayOrder) })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Ultima misura usata per sorgente: la voce più recente dell'utente che ne ha una
        var lastUsed = await drContext.FoodDiaryEntries!.AsNoTracking()
            .Where(e => e.UserId == userId && e.MeasureId != null)
            .GroupBy(e => new { e.FoodId, e.RecipeId })
            .Select(g => new { g.Key.FoodId, g.Key.RecipeId, MeasureId = g.OrderByDescending(x => x.EatenAt).Select(x => x.MeasureId).FirstOrDefault() })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var measuresByFood = measures.Where(m => m.FoodId != null).ToLookup(m => m.FoodId!.Value, m => m.Dto);
        var measuresByRecipe = measures.Where(m => m.RecipeId != null).ToLookup(m => m.RecipeId!.Value, m => m.Dto);
        var lastByFood = lastUsed.Where(l => l.FoodId != null).ToDictionary(l => l.FoodId!.Value, l => l.MeasureId);
        var lastByRecipe = lastUsed.Where(l => l.RecipeId != null).ToDictionary(l => l.RecipeId!.Value, l => l.MeasureId);

        var items = new List<DiaryItemDto>(foods.Count + recipes.Count);
        items.AddRange(foods.Select(f => new DiaryItemDto(
            DiaryItemType.Food, f.Id, f.Name, f.Detail, measuresByFood[f.Id].ToList(), lastByFood.GetValueOrDefault(f.Id))));
        items.AddRange(recipes.Select(r => new DiaryItemDto(
            DiaryItemType.Recipe, r.Id, r.Name, null, measuresByRecipe[r.Id].ToList(), lastByRecipe.GetValueOrDefault(r.Id))));
        return items;
    }
}

/// <summary>Valori nutrizionali di una sorgente e la quantità a cui si riferiscono; <c>IsStale</c> solo per le ricette.</summary>
public sealed record ItemNutrientSource(decimal ReferenceQuantity, bool IsStale, IList<NutrientAmount> Values);

/// <summary>Voci di un giorno e di una sezione (null = senza sezione); <c>UnresolvedCount</c> sono le provvisorie (senza alimento né ricetta).</summary>
public sealed record DiaryCountRow(DateOnly Day, Guid? SectionId, int EntryCount, int UnresolvedCount);

/// <summary>Somma degli snapshot di un nutriente in un giorno e in una sezione (null = senza sezione).</summary>
public sealed record DiarySumRow(DateOnly Day, Guid? SectionId, Guid NutrientId, string NutrientName, decimal Total);

/// <summary>Aggregati del diario per giorno e sezione: conteggi delle voci e somme dei nutrienti.</summary>
public sealed record DiaryAggregate(IList<DiaryCountRow> Counts, IList<DiarySumRow> Sums);

/// <summary>Sezione del diario: nome e ordine di visualizzazione.</summary>
public sealed record DiarySectionInfo(Guid Id, string Name, int DisplayOrder);
