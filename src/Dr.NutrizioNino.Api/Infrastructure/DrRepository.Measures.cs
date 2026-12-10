using Dr.NutrizioNino.Api.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

/// <summary>Sorgente di una misura: esiste (non cancellata) e chi ne è il proprietario (nullo = catalogo).</summary>
public readonly record struct MeasureSourceInfo(bool Exists, Guid? OwnerId);

public partial class DrRepository
{
    /// <summary>Esistenza e proprietario dell'alimento (non cancellato logicamente).</summary>
    public async Task<MeasureSourceInfo> GetFoodSourceInfoAsync(Guid foodId, CancellationToken ct = default)
    {
        var owners = await drContext.Foods!.AsNoTracking()
            .Where(f => f.Id == foodId)
            .Select(f => new { f.OwnerId })
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return owners.Count == 0 ? new MeasureSourceInfo(false, null) : new MeasureSourceInfo(true, owners[0].OwnerId);
    }

    /// <summary>Esistenza e proprietario della ricetta (non cancellata logicamente).</summary>
    public async Task<MeasureSourceInfo> GetRecipeSourceInfoAsync(Guid recipeId, CancellationToken ct = default)
    {
        var owners = await drContext.Recipes!.AsNoTracking()
            .Where(r => r.Id == recipeId)
            .Select(r => new { r.OwnerId })
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return owners.Count == 0 ? new MeasureSourceInfo(false, null) : new MeasureSourceInfo(true, owners[0].OwnerId);
    }

    /// <summary>Misure dell'alimento o della ricetta, nell'ordine di visualizzazione e poi per nome.</summary>
    public async Task<IList<PortionMeasureDto>> GetMeasuresAsync(Guid? foodId, Guid? recipeId, CancellationToken ct = default) =>
        await drContext.PortionMeasures!.AsNoTracking()
            .Where(m => foodId != null ? m.FoodId == foodId : m.RecipeId == recipeId)
            .OrderBy(m => m.DisplayOrder).ThenBy(m => m.Name)
            .Select(m => new PortionMeasureDto(m.Id, m.Name, m.Grams, m.DisplayOrder))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>True se la sorgente ha già una misura con questo nome (escludendo <paramref name="excludeId"/>).</summary>
    public async Task<bool> MeasureNameTakenAsync(Guid? foodId, Guid? recipeId, string name, Guid? excludeId, CancellationToken ct = default) =>
        await drContext.PortionMeasures!.AsNoTracking()
            .Where(m => (foodId != null ? m.FoodId == foodId : m.RecipeId == recipeId) && m.Name == name && m.Id != excludeId)
            .AnyAsync(ct)
            .ConfigureAwait(false);

    public async Task AddMeasureAsync(PortionMeasure measure, CancellationToken ct = default)
    {
        drContext.PortionMeasures!.Add(measure);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Misura tracciata per poterla modificare o cancellare; null se non esiste.</summary>
    public async Task<PortionMeasure?> GetMeasureTrackedAsync(Guid id, CancellationToken ct = default) =>
        await drContext.PortionMeasures!.FirstOrDefaultAsync(m => m.Id == id, ct).ConfigureAwait(false);

    /// <summary>Misura senza tracciamento (lettura per il diario); null se non esiste.</summary>
    public async Task<PortionMeasure?> GetMeasureAsync(Guid id, CancellationToken ct = default) =>
        await drContext.PortionMeasures!.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct).ConfigureAwait(false);

    public async Task SaveMeasureChangesAsync(CancellationToken ct = default) =>
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);

    /// <summary>
    /// Cancella la misura. Le voci di diario che la usano restano valide: MeasureId torna nullo, etichetta e
    /// quantità restano (la FK non ha ON DELETE SET NULL, vedi la migrazione). UpdatedAt (<paramref name="now"/>) aggiornato
    /// per la sync. Azzeramento e cancellazione sono atomici: in una transazione dentro la execution strategy.
    /// </summary>
    public async Task DeleteMeasureAsync(Guid measureId, DateTime now, CancellationToken ct = default)
    {
        var strategy = drContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async token =>
        {
            drContext.ChangeTracker.Clear();
            await using var transaction = await drContext.Database.BeginTransactionAsync(token).ConfigureAwait(false);
            await drContext.FoodDiaryEntries!.IgnoreQueryFilters()
                .Where(e => e.MeasureId == measureId)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.MeasureId, (Guid?)null).SetProperty(e => e.UpdatedAt, now), token)
                .ConfigureAwait(false);
            await drContext.PortionMeasures!
                .Where(m => m.Id == measureId)
                .ExecuteDeleteAsync(token)
                .ConfigureAwait(false);
            await transaction.CommitAsync(token).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>True se il salvataggio è fallito per la violazione dell'indice univoco del nome della misura (race fra due richieste).</summary>
    public static bool IsMeasureNameConflict(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: SqlUniqueIndexViolation or SqlUniqueConstraintViolation } sql
        && sql.Message.Contains(MeasureNameIndexPrefix, StringComparison.OrdinalIgnoreCase);

    // Numeri SQL Server di violazione di indice univoco / vincolo UNIQUE
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    // Prefisso degli indici UX_PortionMeasures_Food_Name / UX_PortionMeasures_Recipe_Name
    private const string MeasureNameIndexPrefix = "UX_PortionMeasures_";
}
