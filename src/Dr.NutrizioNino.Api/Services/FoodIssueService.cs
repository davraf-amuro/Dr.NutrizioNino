using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Problemi sui nutrienti degli alimenti: salvataggio dei warning della bozza (con chiusura automatica
/// quando un aggiornamento li risolve), segnalazioni della skill, elenco e chiusura dal backoffice.
/// </summary>
public class FoodIssueService(DrRepository repository, ILogger<FoodIssueService> logger)
{
    /// <summary>Lunghezza massima di FoodIssues.Message.</summary>
    public const int MaxMessageLength = 400;

    /// <summary>Chiusura fatta dal server quando un update elimina il warning.</summary>
    public const string SystemResolver = "system";

    private const int McpListLimit = 200;

    /// <summary>
    /// Allinea i problemi di sorgente <c>mcp</c> di un alimento ai warning della bozza salvata:
    /// i nuovi si creano, quelli già aperti restano (messaggio aggiornato) e, con <paramref name="closeMissing"/>,
    /// quelli che non compaiono più si chiudono con <c>ResolvedBy = system</c>. I problemi di altre sorgenti non si toccano.
    /// </summary>
    public async Task<IList<FoodIssueSummary>> SyncFromDraftAsync(
        Guid foodId, IReadOnlyList<DraftWarning> warnings, Guid? batchId, bool closeMissing, CancellationToken ct)
    {
        var desired = warnings
            .Select(w => new NewFoodIssue(
                w.Warning.Code, w.NutrientId, Truncate(w.Warning.Message), FoodIssueCodes.SeverityOf(w.Warning.Code)))
            .GroupBy(w => (w.Code, w.NutrientId))
            .Select(g => g.First())
            .ToList();

        var open = await repository.GetOpenFoodIssuesTrackedAsync(foodId, null, ct).ConfigureAwait(false);
        var now = DateTime.UtcNow;
        var created = new List<FoodIssue>();
        var closed = 0;

        foreach (var item in desired)
        {
            var existing = open.FirstOrDefault(i => i.Code == item.Code && i.NutrientId == item.NutrientId);
            if (existing is null)
            {
                created.Add(NewIssue(foodId, item, FoodIssueSource.Mcp, batchId, now));
            }
            else if (existing.Source == FoodIssueSource.Mcp)
            {
                // Stesso problema ancora presente: aggiorno solo il testo, i valori possono essere cambiati.
                existing.Message = item.Message;
            }
        }

        if (closeMissing)
        {
            foreach (var stale in open.Where(i => i.Source == FoodIssueSource.Mcp && !desired.Any(d => d.Code == i.Code && d.NutrientId == i.NutrientId)))
            {
                stale.ResolvedAt = now;
                stale.ResolvedBy = SystemResolver;
                closed++;
            }
        }

        await repository.SaveFoodIssuesAsync(created, ct).ConfigureAwait(false);
        logger.LogInformation(
            "Food issues synced: {Created} created, {Closed} closed for FoodId {FoodId} (BatchId {BatchId})",
            created.Count, closed, foodId, batchId);

        return desired.Select(d => new FoodIssueSummary(d.Code, d.Message)).ToList();
    }

    /// <summary>Registra un problema segnalato dalla skill. Idempotente: con lo stesso (alimento, codice, nutriente) già aperto restituisce quello.</summary>
    public async Task<FoodIssueReportResult> ReportAsync(
        Guid foodId, string code, string message, string severity, Guid? nutrientId, Guid? batchId, CancellationToken ct)
    {
        if (!await repository.FoodExistsAsync(foodId, ct).ConfigureAwait(false))
        {
            throw new FoodDraftException($"Food {foodId} not found.");
        }

        var existing = await repository.FindOpenFoodIssueAsync(foodId, code, nutrientId, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            return new FoodIssueReportResult(existing.Id, Created: false);
        }

        var issue = NewIssue(foodId, new NewFoodIssue(code, nutrientId, Truncate(message), severity), FoodIssueSource.Skill, batchId, DateTime.UtcNow);
        await repository.SaveFoodIssuesAsync([issue], ct).ConfigureAwait(false);
        logger.LogInformation("Food issue reported: {Code} for FoodId {FoodId} (BatchId {BatchId})", code, foodId, batchId);
        return new FoodIssueReportResult(issue.Id, Created: true);
    }

    /// <summary>Problemi aperti di un alimento in forma compatta (per get_food).</summary>
    public async Task<IList<FoodIssueSummary>> GetOpenSummariesAsync(Guid foodId, CancellationToken ct)
    {
        var issues = await repository.GetFoodIssuesAsync(FoodIssueStatusFilter.Open, null, foodId, McpListLimit, ct).ConfigureAwait(false);
        return issues.Select(i => new FoodIssueSummary(i.Code, i.Message)).ToList();
    }

    /// <summary>Elenco problemi per stato, lotto e alimento; il tetto di righe protegge la risposta.</summary>
    public async Task<IList<FoodIssueDto>> ListAsync(string status, Guid? batchId, Guid? foodId, CancellationToken ct) =>
        await repository.GetFoodIssuesAsync(status, batchId, foodId, DrRepository.MaxFoodIssuesListed, ct).ConfigureAwait(false);

    /// <summary>Elenco per i tool MCP, limitato a poche righe per non riempire il contesto del modello.</summary>
    public async Task<IList<FoodIssueDto>> ListForMcpAsync(string status, Guid? batchId, Guid? foodId, CancellationToken ct) =>
        await repository.GetFoodIssuesAsync(status, batchId, foodId, McpListLimit, ct).ConfigureAwait(false);

    public async Task<IList<FoodIssueOpenCountDto>> GetOpenCountsAsync(CancellationToken ct) =>
        await repository.GetOpenFoodIssueCountsAsync(ct).ConfigureAwait(false);

    /// <summary>Chiude un problema a nome di <paramref name="resolvedBy"/>.</summary>
    public async Task<ResolveIssueOutcome> ResolveAsync(Guid id, string resolvedBy, CancellationToken ct)
    {
        var outcome = await repository.ResolveFoodIssueAsync(id, Truncate(resolvedBy, 100), ct).ConfigureAwait(false);
        if (outcome == ResolveIssueOutcome.Resolved)
        {
            logger.LogInformation("Food issue resolved: {IssueId}", id);
        }

        return outcome;
    }

    private static FoodIssue NewIssue(Guid foodId, NewFoodIssue item, string source, Guid? batchId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        FoodId = foodId,
        Code = item.Code,
        NutrientId = item.NutrientId,
        Message = item.Message,
        Severity = item.Severity,
        Source = source,
        BatchId = batchId,
        CreatedAt = now,
    };

    private static string Truncate(string text, int max = MaxMessageLength) =>
        text.Length <= max ? text : text[..max];
}
