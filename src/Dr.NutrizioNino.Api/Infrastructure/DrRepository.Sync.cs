using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    // Le colonne datetime2 tornano con Kind Unspecified: nel contratto sono UTC, e così vanno serializzate (suffisso Z).
    private static DateTime WithUtcKind(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    /// <summary>Unità di misura per il telefono, in ordine di nome.</summary>
    public async Task<IList<SyncUnitDto>> GetSyncUnitsAsync(CancellationToken ct = default) =>
        await drContext.UnitsOfMeasures!
            .AsNoTracking()
            .OrderBy(u => u.Name)
            .Select(u => new SyncUnitDto(u.Id, u.Name, u.Abbreviation))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Catalogo dei nutrienti nell'ordine della scheda.</summary>
    public async Task<IList<SyncNutrientDto>> GetSyncNutrientsAsync(CancellationToken ct = default) =>
        await drContext.Nutrients!
            .AsNoTracking()
            .OrderBy(n => n.PositionOrder)
            .Select(n => new SyncNutrientDto(n.Id, n.Name, n.DefaultUnitOfMeasureId, n.PositionOrder))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Tutte le marche, in ordine di nome.</summary>
    public async Task<IList<NamedLookupDto>> GetSyncBrandsAsync(CancellationToken ct = default) =>
        await drContext.Brands!
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new NamedLookupDto(b.Id, b.Name))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>
    /// Pagina di alimenti modificati dopo <paramref name="since"/> (tutti, anche privati di altri utenti, e i
    /// cancellati come tombstone), in ordine stabile (UpdatedAt, Id). La riga in più letta serve solo a sapere se c'è altro.
    /// </summary>
    public async Task<(IList<SyncFoodDto> Items, bool HasMore, string? NextCursor)> GetSyncFoodsPageAsync(DateTime? since, int page, SyncCursor? cursor = null, int pageSize = SyncLimits.PageSize, CancellationToken ct = default)
    {
        // IgnoreQueryFilters: i cancellati logici devono arrivare al telefono
        var query = drContext.Foods!.IgnoreQueryFilters().AsNoTracking();
        if (since is { } from)
        {
            query = query.Where(f => f.UpdatedAt > from);
        }

        // Keyset: riparte dopo l'ultima riga ricevuta. CompareTo su Guid è tradotto in SQL (ordinamento
        // uniqueidentifier di SQL Server, lo stesso dell'ORDER BY): nessuna valutazione lato client.
        if (cursor is { } after)
        {
            var (afterAt, afterId) = (after.UpdatedAtUtc, after.Id);
            query = query.Where(f => f.UpdatedAt > afterAt || (f.UpdatedAt == afterAt && f.Id.CompareTo(afterId) > 0));
        }

        var rows = await query
            .OrderBy(f => f.UpdatedAt).ThenBy(f => f.Id)
            .Skip(cursor is null ? page * pageSize : 0)
            .Take(pageSize + 1)
            .Select(f => new SyncFoodDto(
                f.Id,
                f.Name,
                f.Quantity,
                f.UnitOfMeasureId,
                f.BrandId,
                f.Barcode,
                f.OwnerId,
                f.FoodsNutrients.Select(n => new SyncNutrientValueDto(n.NutrientId, n.Quantity, n.UnitOfMeasureId)).ToList(),
                f.UpdatedAt,
                f.IsDeleted))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return TrimPage(rows, pageSize, f => new SyncCursor(f.UpdatedAt, f.Id), f => f with { UpdatedAt = WithUtcKind(f.UpdatedAt) });
    }

    /// <summary>Pagina di ricette modificate dopo <paramref name="since"/> (tutte, con ingredienti e nutrienti, cancellate incluse).</summary>
    public async Task<(IList<SyncRecipeDto> Items, bool HasMore, string? NextCursor)> GetSyncRecipesPageAsync(DateTime? since, int page, SyncCursor? cursor = null, int pageSize = SyncLimits.PageSize, CancellationToken ct = default)
    {
        var query = drContext.Recipes!.IgnoreQueryFilters().AsNoTracking();
        if (since is { } from)
        {
            query = query.Where(r => r.UpdatedAt > from);
        }

        // Keyset: riparte dopo l'ultima riga ricevuta. CompareTo su Guid è tradotto in SQL (ordinamento
        // uniqueidentifier di SQL Server, lo stesso dell'ORDER BY): nessuna valutazione lato client.
        if (cursor is { } after)
        {
            var (afterAt, afterId) = (after.UpdatedAtUtc, after.Id);
            query = query.Where(r => r.UpdatedAt > afterAt || (r.UpdatedAt == afterAt && r.Id.CompareTo(afterId) > 0));
        }

        var rows = await query
            .OrderBy(r => r.UpdatedAt).ThenBy(r => r.Id)
            .Skip(cursor is null ? page * pageSize : 0)
            .Take(pageSize + 1)
            .Select(r => new SyncRecipeDto(
                r.Id,
                r.Name,
                r.WeightGrams,
                r.UnitOfMeasureId,
                r.OwnerId,
                r.IsNutritionStale,
                r.RecipeIngredients.Select(i => new SyncRecipeIngredientDto(i.FoodId, i.QuantityGrams)).ToList(),
                r.RecipeNutrients.Select(n => new SyncNutrientValueDto(n.NutrientId, n.Quantity, n.UnitOfMeasureId)).ToList(),
                r.UpdatedAt,
                r.IsDeleted))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return TrimPage(rows, pageSize, r => new SyncCursor(r.UpdatedAt, r.Id), r => r with { UpdatedAt = WithUtcKind(r.UpdatedAt) });
    }

    /// <summary>Pagina di voci di diario dell'utente modificate dopo <paramref name="since"/>, cancellate incluse.</summary>
    public async Task<(IList<SyncDiaryEntryDto> Items, bool HasMore, string? NextCursor)> GetSyncDiaryPageAsync(Guid userId, DateTime? since, int page, SyncCursor? cursor = null, int pageSize = SyncLimits.PageSize, CancellationToken ct = default)
    {
        // Il filtro per utente è sempre applicato: il diario di un altro utente non esce mai da qui
        var query = drContext.FoodDiaryEntries!.IgnoreQueryFilters().AsNoTracking().Where(e => e.UserId == userId);
        if (since is { } from)
        {
            query = query.Where(e => e.UpdatedAt > from);
        }

        // Keyset: riparte dopo l'ultima riga ricevuta. CompareTo su Guid è tradotto in SQL (ordinamento
        // uniqueidentifier di SQL Server, lo stesso dell'ORDER BY): nessuna valutazione lato client.
        if (cursor is { } after)
        {
            var (afterAt, afterId) = (after.UpdatedAtUtc, after.Id);
            query = query.Where(e => e.UpdatedAt > afterAt || (e.UpdatedAt == afterAt && e.Id.CompareTo(afterId) > 0));
        }

        var rows = await query
            .OrderBy(e => e.UpdatedAt).ThenBy(e => e.Id)
            .Skip(cursor is null ? page * pageSize : 0)
            .Take(pageSize + 1)
            .Select(e => new SyncDiaryEntryDto(
                e.Id, e.EatenAt, e.SectionId, e.FoodId, e.FoodName, e.Grams, e.UpdatedAt, e.IsDeleted,
                e.RecipeId, e.MeasureLabel, e.MeasureQuantity,
                e.Nutrients
                    .Where(n => n.Nutrient.Name == FoodDraftCalculator.NutrientNames.Energy)
                    .Select(n => (decimal?)n.Quantity)
                    .FirstOrDefault()))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return TrimPage(rows, pageSize, e => new SyncCursor(e.UpdatedAt, e.Id), e => e with { UpdatedAt = WithUtcKind(e.UpdatedAt) });
    }

    /// <summary>Voce di diario per id, tracciata e anche se cancellata logicamente (serve a riesumarla); di qualsiasi utente: il chiamante verifica il proprietario.</summary>
    public async Task<FoodDiaryEntry?> GetDiaryEntryForSyncAsync(Guid id, CancellationToken ct = default) =>
        await drContext.FoodDiaryEntries!
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            .ConfigureAwait(false);

    /// <summary>Nome di un alimento non cancellato, di chiunque (il telefono vede tutti gli alimenti); null se non esiste.</summary>
    public async Task<string?> GetFoodNameAsync(Guid foodId, CancellationToken ct = default) =>
        await drContext.Foods!
            .AsNoTracking()
            .Where(f => f.Id == foodId)
            .Select(f => f.Name)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    /// <summary>True se l'id ricetta è già occupato, anche da una ricetta cancellata logicamente.</summary>
    public async Task<bool> RecipeIdExistsAsync(Guid id, CancellationToken ct = default) =>
        await drContext.Recipes!
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(r => r.Id == id, ct)
            .ConfigureAwait(false);

    // Toglie la riga in più letta per capire se ci sono altre pagine, normalizza i campi e calcola il cursore
    // dell'ultima riga restituita (null se non c'è altro). UpdatedAt è quello letto da datetime2 (7 decimali).
    private static (IList<T> Items, bool HasMore, string? NextCursor) TrimPage<T>(List<T> rows, int pageSize, Func<T, SyncCursor> cursorOf, Func<T, T> normalize)
    {
        var hasMore = rows.Count > pageSize;
        var page = rows.Take(pageSize).ToList();
        string? nextCursor = null;
        if (hasMore && page.Count > 0)
        {
            var last = cursorOf(page[^1]);
            nextCursor = SyncCursor.Format(last.UpdatedAtUtc, last.Id);
        }

        return (page.Select(normalize).ToList(), hasMore, nextCursor);
    }
}
