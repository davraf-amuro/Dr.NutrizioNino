using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Infrastructure;

public partial class DrRepository
{
    /// <summary>Limite di righe restituite da un elenco di problemi.</summary>
    public const int MaxFoodIssuesListed = 1000;

    /// <summary>Problemi aperti di un alimento, tracciati dal contesto per poterli chiudere; filtro facoltativo sulla sorgente.</summary>
    public async Task<IList<FoodIssue>> GetOpenFoodIssuesTrackedAsync(Guid foodId, string? source = null, CancellationToken ct = default) =>
        await drContext.FoodIssues!
            .Where(i => i.FoodId == foodId && i.ResolvedAt == null && (source == null || i.Source == source))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Aggiunge i nuovi problemi e salva anche le modifiche ai problemi già tracciati (chiusure e messaggi aggiornati).</summary>
    public async Task SaveFoodIssuesAsync(IEnumerable<FoodIssue> added, CancellationToken ct = default)
    {
        drContext.FoodIssues!.AddRange(added);
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    /// <summary>True se l'alimento esiste.</summary>
    public async Task<bool> FoodExistsAsync(Guid foodId, CancellationToken ct = default) =>
        await drContext.Foods!.AsNoTracking().AnyAsync(f => f.Id == foodId, ct).ConfigureAwait(false);

    /// <summary>Id e nome di catalogo del nutriente per nome esatto (collation del DB), per risolvere un testo libero.</summary>
    public async Task<Guid?> FindNutrientIdByNameAsync(string name, CancellationToken ct = default) =>
        await drContext.Nutrients!
            .AsNoTracking()
            .Where(n => n.Name == name)
            .Select(n => (Guid?)n.Id)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Problema aperto con la stessa chiave (alimento, codice, nutriente), se esiste.</summary>
    public async Task<FoodIssue?> FindOpenFoodIssueAsync(Guid foodId, string code, Guid? nutrientId, CancellationToken ct = default) =>
        await drContext.FoodIssues!
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.FoodId == foodId && i.Code == code && i.NutrientId == nutrientId && i.ResolvedAt == null, ct)
            .ConfigureAwait(false);

    /// <summary>Elenco problemi con nome dell'alimento e del nutriente, dal più recente. <paramref name="status"/>: open, resolved, all.</summary>
    public async Task<IList<FoodIssueDto>> GetFoodIssuesAsync(
        string status, Guid? batchId, Guid? foodId, int take = MaxFoodIssuesListed, CancellationToken ct = default)
    {
        var query = drContext.FoodIssues!.AsNoTracking().AsQueryable();
        if (status == FoodIssueStatusFilter.Open)
        {
            query = query.Where(i => i.ResolvedAt == null);
        }
        else if (status == FoodIssueStatusFilter.Resolved)
        {
            query = query.Where(i => i.ResolvedAt != null);
        }

        if (batchId.HasValue)
        {
            query = query.Where(i => i.BatchId == batchId.Value);
        }

        if (foodId.HasValue)
        {
            query = query.Where(i => i.FoodId == foodId.Value);
        }

        // Date lette come datetime2 (UTC senza Kind): le riporto in memoria a UTC esplicito, così il JSON porta l'offset.
        var rows = await query
            .OrderByDescending(i => i.CreatedAt)
            .Take(take)
            .Select(i => new
            {
                i.Id,
                i.FoodId,
                FoodName = i.Food.Name,
                i.Code,
                i.NutrientId,
                NutrientName = i.Nutrient != null ? i.Nutrient.Name : null,
                i.Message,
                i.Severity,
                i.Source,
                i.BatchId,
                i.CreatedAt,
                i.ResolvedAt,
                i.ResolvedBy,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return rows
            .Select(r => new FoodIssueDto(
                r.Id, r.FoodId, r.FoodName, r.Code, r.NutrientId, r.NutrientName, r.Message, r.Severity, r.Source, r.BatchId,
                AsUtc(r.CreatedAt), r.ResolvedAt.HasValue ? AsUtc(r.ResolvedAt.Value) : null, r.ResolvedBy))
            .ToList();
    }

    /// <summary>Numero di problemi aperti per alimento (solo gli alimenti che ne hanno).</summary>
    public async Task<IList<FoodIssueOpenCountDto>> GetOpenFoodIssueCountsAsync(CancellationToken ct = default) =>
        await drContext.FoodIssues!
            .AsNoTracking()
            .Where(i => i.ResolvedAt == null)
            .GroupBy(i => i.FoodId)
            .Select(g => new FoodIssueOpenCountDto(g.Key, g.Count()))
            .ToListAsync(ct)
            .ConfigureAwait(false);

    /// <summary>Chiude un problema se è aperto; distingue "non trovato" da "già risolto".</summary>
    public async Task<ResolveIssueOutcome> ResolveFoodIssueAsync(Guid id, string resolvedBy, CancellationToken ct = default)
    {
        var record = await drContext.FoodIssues!.FirstOrDefaultAsync(i => i.Id == id, ct).ConfigureAwait(false);
        if (record is null)
        {
            return ResolveIssueOutcome.NotFound;
        }

        if (record.ResolvedAt.HasValue)
        {
            return ResolveIssueOutcome.AlreadyResolved;
        }

        record.ResolvedAt = DateTime.UtcNow;
        record.ResolvedBy = resolvedBy;
        await drContext.SaveChangesAsync(ct).ConfigureAwait(false);
        return ResolveIssueOutcome.Resolved;
    }

    private static DateTimeOffset AsUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
