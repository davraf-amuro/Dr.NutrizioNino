using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>Application service for the user's daily nutritional target (current value, no history).</summary>
public class NutritionalTargetService(DrNutrizioNinoContext context, ILogger<NutritionalTargetService> logger)
{
    /// <summary>Returns the user's current target, or null if never set.</summary>
    public async Task<NutritionalTargetDto?> GetAsync(Guid userId, CancellationToken ct = default)
    {
        // Leggo da DB l'eventuale riga unica dell'obiettivo utente
        return await context.NutritionalTargets!
            .Where(t => t.UserId == userId)
            .Select(t => new NutritionalTargetDto(t.KcalTarget, t.CarbsTarget, t.ProteinTarget, t.FatTarget, t.UpdatedAt, t.Source, t.SourceCardId))
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>Creates or updates the user's unique target row with manual values (upsert).</summary>
    public async Task<NutritionalTargetDto> UpsertAsync(Guid userId, SetNutritionalTargetDto request, CancellationToken ct = default)
    {
        var target = await GetOrAddAsync(userId, ct);

        target.KcalTarget = request.KcalTarget;
        target.CarbsTarget = request.CarbsTarget;
        target.ProteinTarget = request.ProteinTarget;
        target.FatTarget = request.FatTarget;
        target.Source = NutritionalTargetSource.Manual;
        target.SourceCardId = null;
        target.UpdatedAt = DateTime.UtcNow;

        // Scrivo su DB la riga creata/aggiornata
        await context.SaveChangesAsync(ct);

        return ToDto(target);
    }

    /// <summary>
    /// Copies the user's latest Sciaudone card into the target (carbs from the residual formula when available).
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

        var target = await GetOrAddAsync(userId, ct);
        CopyFromCard(target, card);

        // Scrivo su DB l'obiettivo copiato dalla scheda
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Obiettivo dell'utente {UserId} copiato dalla scheda {CardId}", userId, card.Id);
        return ToDto(target);
    }

    /// <summary>
    /// Stages a target copied from the card only when the user has none yet, without saving:
    /// the caller's SaveChanges writes card and target together.
    /// </summary>
    public async Task StageFromCardIfMissingAsync(Guid userId, SciaudoneCard card, CancellationToken ct = default)
    {
        // Leggo da DB se l'utente ha già un obiettivo: in quel caso non lo sovrascrivo
        var exists = await context.NutritionalTargets!.AnyAsync(t => t.UserId == userId, ct);
        if (exists)
        {
            return;
        }

        var target = new NutritionalTarget { Id = Guid.NewGuid(), UserId = userId };
        CopyFromCard(target, card);
        context.NutritionalTargets!.Add(target);

        logger.LogInformation("Primo obiettivo dell'utente {UserId} creato dalla scheda {CardId}", userId, card.Id);
    }

    /// <summary>Existing target row of the user, or a new tracked one.</summary>
    private async Task<NutritionalTarget> GetOrAddAsync(Guid userId, CancellationToken ct)
    {
        // Cerco la riga esistente per aggiornarla, altrimenti ne creo una nuova
        var existing = await context.NutritionalTargets!
            .FirstOrDefaultAsync(t => t.UserId == userId, ct);

        if (existing is not null)
        {
            return existing;
        }

        existing = new NutritionalTarget { Id = Guid.NewGuid(), UserId = userId };
        context.NutritionalTargets!.Add(existing);
        return existing;
    }

    /// <summary>Card values into the target: carbs from the residual formula, the client's formula on older cards.</summary>
    private static void CopyFromCard(NutritionalTarget target, SciaudoneCard card)
    {
        target.KcalTarget = card.Kcal;
        target.ProteinTarget = card.ProteinG;
        target.FatTarget = card.FatG;
        target.CarbsTarget = card.CarbsResidualG ?? card.CarbsG;
        target.Source = NutritionalTargetSource.Card;
        target.SourceCardId = card.Id;
        target.UpdatedAt = DateTime.UtcNow;
    }

    private static NutritionalTargetDto ToDto(NutritionalTarget t) =>
        new(t.KcalTarget, t.CarbsTarget, t.ProteinTarget, t.FatTarget, t.UpdatedAt, t.Source, t.SourceCardId);
}
