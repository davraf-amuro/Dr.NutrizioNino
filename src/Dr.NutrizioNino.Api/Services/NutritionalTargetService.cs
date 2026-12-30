using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Application service for the user's daily nutritional target. Every change is a row valid from the user's local day;
/// a second change on the same day updates that row, so past days keep the target they had.
/// </summary>
public class NutritionalTargetService(DrNutrizioNinoContext context, TimeProvider timeProvider, ILogger<NutritionalTargetService> logger)
{
    /// <summary>Returns the target valid today, or null if never set.</summary>
    public async Task<NutritionalTargetDto?> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var today = UserDay.Today(timeProvider);
        return (await GetForDaysAsync(userId, [today], ct)).GetValueOrDefault(today);
    }

    /// <summary>Target valid on each requested day, with a single query; days before the first target are absent.</summary>
    public async Task<IReadOnlyDictionary<DateOnly, NutritionalTargetDto>> GetForDaysAsync(
        Guid userId, IReadOnlyCollection<DateOnly> days, CancellationToken ct = default)
    {
        if (days.Count == 0)
        {
            return new Dictionary<DateOnly, NutritionalTargetDto>();
        }

        // Leggo da DB gli obiettivi iniziati entro l'ultimo giorno richiesto, dal più recente
        var last = days.Max();
        var targets = await context.NutritionalTargets!
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.ValidFrom <= last)
            .OrderByDescending(t => t.ValidFrom)
            .ToListAsync(ct);

        var result = new Dictionary<DateOnly, NutritionalTargetDto>();
        foreach (var day in days)
        {
            if (targets.Find(t => t.ValidFrom <= day) is { } target)
            {
                result[day] = ToDto(target);
            }
        }

        return result;
    }

    /// <summary>Sets today's target with manual values.</summary>
    public async Task<NutritionalTargetDto> UpsertAsync(Guid userId, SetNutritionalTargetDto request, CancellationToken ct = default)
    {
        var target = await GetOrAddTodayAsync(userId, ct);

        target.KcalTarget = request.KcalTarget;
        target.CarbsTarget = request.CarbsTarget;
        target.ProteinTarget = request.ProteinTarget;
        target.FiberTarget = request.FiberTarget;
        target.FatTarget = request.FatTarget;
        target.Source = NutritionalTargetSource.Manual;
        target.SourceCardId = null;
        target.SourceEnergyCardId = null;
        target.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        // Leggo da DB il peso ideale dell'ultima misurazione: base del range delle proteine
        target.IdealWeightKg = await context.UserProfileEntries
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => e.IdealWeightKg)
            .FirstOrDefaultAsync(ct);

        // Scrivo su DB la riga creata/aggiornata
        await context.SaveChangesAsync(ct);

        return ToDto(target);
    }

    /// <summary>
    /// Copies the user's latest Sciaudone card into today's target (carbs from the residual formula when available).
    /// Returns null when the user has no card.
    /// </summary>
    public async Task<NutritionalTargetDto?> ApplyFromLatestCardAsync(Guid userId, CancellationToken ct = default)
    {
        // Leggo da DB la scheda più recente dell'utente
        var card = await context.SciaudoneCards!
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ComputedAt)
            .FirstOrDefaultAsync(ct);

        if (card is null)
        {
            logger.LogInformation("Obiettivo non copiato per l'utente {UserId}: nessuna scheda disponibile", userId);
            return null;
        }

        var target = await GetOrAddTodayAsync(userId, ct);
        CopyFromCard(target, card);

        // Scrivo su DB l'obiettivo copiato dalla scheda
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Obiettivo dell'utente {UserId} copiato dalla scheda {CardId}", userId, card.Id);
        return ToDto(target);
    }

    /// <summary>Copies the user's latest energy card into today's target; null when the user has no energy card.</summary>
    public async Task<NutritionalTargetDto?> ApplyFromLatestEnergyCardAsync(Guid userId, CancellationToken ct = default)
    {
        // Leggo da DB la scheda energetica più recente dell'utente
        var card = await context.EnergyCards!
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ComputedAt)
            .FirstOrDefaultAsync(ct);

        if (card is null)
        {
            logger.LogInformation("Obiettivo non copiato per l'utente {UserId}: nessuna scheda energetica disponibile", userId);
            return null;
        }

        var target = await GetOrAddTodayAsync(userId, ct);
        CopyFromEnergyCard(target, card);

        // Scrivo su DB l'obiettivo copiato dalla scheda energetica
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Obiettivo dell'utente {UserId} copiato dalla scheda energetica {CardId}", userId, card.Id);
        return ToDto(target);
    }

    /// <summary>
    /// Stages a target copied from the energy card only when the user has none yet, without saving:
    /// the caller's SaveChanges writes card and target together.
    /// </summary>
    public async Task StageFromEnergyCardIfMissingAsync(Guid userId, EnergyCard card, CancellationToken ct = default)
    {
        // Leggo da DB se l'utente ha già un obiettivo: in quel caso non lo sovrascrivo
        var exists = await context.NutritionalTargets!.AnyAsync(t => t.UserId == userId, ct);
        if (exists)
        {
            return;
        }

        CopyFromEnergyCard(await GetOrAddTodayAsync(userId, ct), card);
        logger.LogInformation("Primo obiettivo dell'utente {UserId} creato dalla scheda energetica {CardId}", userId, card.Id);
    }

    /// <summary>Row starting today, or a new tracked one.</summary>
    private async Task<NutritionalTarget> GetOrAddTodayAsync(Guid userId, CancellationToken ct)
    {
        var today = UserDay.Today(timeProvider);

        // Cerco la riga di oggi per aggiornarla, altrimenti ne creo una nuova e quella precedente resta com'è
        var existing = await context.NutritionalTargets!
            .FirstOrDefaultAsync(t => t.UserId == userId && t.ValidFrom == today, ct);

        if (existing is not null)
        {
            return existing;
        }

        existing = new NutritionalTarget { Id = Guid.NewGuid(), UserId = userId, ValidFrom = today };
        context.NutritionalTargets!.Add(existing);
        return existing;
    }

    /// <summary>Card values into the target: carbs from the residual formula, the client's formula on older cards.</summary>
    private void CopyFromCard(NutritionalTarget target, SciaudoneCard card)
    {
        target.KcalTarget = card.Kcal;
        target.ProteinTarget = card.ProteinG;
        target.FatTarget = card.FatG;
        target.FiberTarget = card.FiberG;
        target.CarbsTarget = card.CarbsResidualG ?? card.CarbsG;
        target.IdealWeightKg = card.IdealWeightKg;
        target.Source = NutritionalTargetSource.Card;
        target.SourceCardId = card.Id;
        target.SourceEnergyCardId = null;
        target.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    private void CopyFromEnergyCard(NutritionalTarget target, EnergyCard card)
    {
        target.KcalTarget = card.Kcal;
        target.CarbsTarget = card.CarbsG;
        target.ProteinTarget = card.ProteinG;
        target.FiberTarget = card.FiberG;
        target.FatTarget = card.FatG;
        target.IdealWeightKg = card.IdealWeightKg;
        target.Source = NutritionalTargetSource.Energy;
        target.SourceCardId = null;
        target.SourceEnergyCardId = card.Id;
        target.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    private static NutritionalTargetDto ToDto(NutritionalTarget t) =>
        new(t.KcalTarget, t.CarbsTarget, t.ProteinTarget, t.FiberTarget, t.FatTarget, t.ValidFrom, t.UpdatedAt,
            t.Source, t.SourceCardId, t.SourceEnergyCardId,
            TargetRangeCalculator.Calculate(t.KcalTarget, t.CarbsTarget, t.ProteinTarget, t.FiberTarget, t.FatTarget, t.IdealWeightKg));
}
