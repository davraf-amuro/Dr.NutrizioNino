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

    /// <summary>Voci provvisorie (alimento non ancora nel DB) dell'utente, dalla più vecchia.</summary>
    public async Task<IList<DiaryEntryDto>> GetUnresolvedDiaryAsync(Guid userId, CancellationToken ct = default) =>
        await DiaryEntryProjection(
                drContext.FoodDiaryEntries!.AsNoTracking()
                    .Where(e => e.UserId == userId && e.FoodId == null)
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

    /// <summary>Alimenti visibili al proprietario (senza proprietario, oppure suoi), con la marca come dettaglio.</summary>
    public async Task<IList<FoodLookupDto>> GetFoodLookupsAsync(Guid ownerId, CancellationToken ct = default) =>
        await drContext.Foods!
            .AsNoTracking()
            .Where(f => f.OwnerId == null || f.OwnerId == ownerId)
            .OrderBy(f => f.Name)
            .Select(f => new FoodLookupDto(f.Id, f.Name, f.Brand != null ? f.Brand.Name : null))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    // Proiezione comune delle voci: le kcal vengono dalla riga "Energia" dell'alimento, riportata ai grammi mangiati.
    // Nulle per le voci provvisorie. La divisione per la quantità di riferimento dell'alimento è la stessa della vista dei totali.
    private IQueryable<DiaryEntryDto> DiaryEntryProjection(IQueryable<FoodDiaryEntry> entries) =>
        entries.Select(e => new DiaryEntryDto(
            e.Id,
            e.EatenAt,
            e.SectionId,
            e.Section != null ? e.Section.Name : null,
            e.FoodId,
            e.FoodName,
            e.Grams,
            e.FoodId == null || e.Food!.Quantity <= 0
                ? null
                : drContext.FoodsNutrients!
                    .Where(fn => fn.FoodId == e.FoodId && fn.Nutrient.Name == FoodDraftCalculator.NutrientNames.Energy)
                    .Select(fn => (decimal?)(fn.Quantity * e.Grams / e.Food.Quantity))
                    .FirstOrDefault()));
}
