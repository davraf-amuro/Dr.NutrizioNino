using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

public class UserProfileService(DrNutrizioNinoContext context, SciaudoneCardService sciaudoneCards, EnergyCardService energyCards, NutritionalTargetService targets)
{
    public async Task<IList<ProfileEntryResponse>> GetHistoryAsync(Guid userId, CancellationToken ct = default)
    {
        return await context.UserProfileEntries
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => new ProfileEntryResponse(e.Id, e.RecordedAt, e.WeightKg, e.IdealWeightKg, e.HeightCm, e.Sex, e.Job))
            .ToListAsync(ct);
    }

    public async Task<ProfileEntryResponse?> GetCurrentAsync(Guid userId, CancellationToken ct = default)
    {
        return await context.UserProfileEntries
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => new ProfileEntryResponse(e.Id, e.RecordedAt, e.WeightKg, e.IdealWeightKg, e.HeightCm, e.Sex, e.Job))
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Registra una misurazione e, se i dati bastano, la scheda energetica e quella Sciaudone (confronto) nella stessa
    /// transazione; se l'utente non ha ancora un obiettivo giornaliero, lo crea copiando la scheda energetica.
    /// </summary>
    public async Task<ProfileEntryResponse> AddEntryAsync(Guid userId, AddProfileEntryRequest request, CancellationToken ct = default)
    {
        var entry = new UserProfileEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RecordedAt = DateTime.UtcNow,
            WeightKg = request.WeightKg,
            IdealWeightKg = request.IdealWeightKg,
            HeightCm = request.HeightCm,
            Sex = request.Sex,
            Job = request.Job
        };

        return await SaveEntryAsync(entry, withEnergyCard: true, ct);
    }

    /// <summary>
    /// Pesata rapida: nuova misurazione con il solo peso cambiato, il resto copiato dall'ultima. Null se non ce n'è una.
    /// La scheda energetica si ricalcola solo se ne esiste già una (livello di attività già confermato con le nuove
    /// descrizioni); l'obiettivo giornaliero non cambia mai da solo.
    /// </summary>
    public async Task<ProfileEntryResponse?> AddWeightAsync(Guid userId, decimal weightKg, CancellationToken ct = default)
    {
        // Leggo da DB l'ultima misurazione da cui copiare gli altri dati
        var last = await context.UserProfileEntries
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.RecordedAt)
            .FirstOrDefaultAsync(ct);
        if (last is null)
        {
            return null;
        }

        var entry = new UserProfileEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RecordedAt = DateTime.UtcNow,
            WeightKg = weightKg,
            IdealWeightKg = last.IdealWeightKg,
            HeightCm = last.HeightCm,
            Sex = last.Sex,
            Job = last.Job
        };

        return await SaveEntryAsync(entry, await energyCards.GetLatestAsync(userId, ct) is not null, ct);
    }

    private async Task<ProfileEntryResponse> SaveEntryAsync(UserProfileEntry entry, bool withEnergyCard, CancellationToken ct)
    {
        context.UserProfileEntries.Add(entry);

        // Accodo le schede calcolate: restano null se mancano dati
        sciaudoneCards.StageForEntry(entry);
        var energyCard = withEnergyCard ? await energyCards.StageForEntryAsync(entry, pace: null, ct) : null;

        // Prima scheda senza obiettivo: l'obiettivo nasce dalla scheda, nella stessa transazione
        if (energyCard is not null)
        {
            await targets.StageFromEnergyCardIfMissingAsync(entry.UserId, energyCard, ct);
        }

        // Scrivo su DB misurazione e schede in un'unica SaveChanges
        await context.SaveChangesAsync(ct);

        return new ProfileEntryResponse(entry.Id, entry.RecordedAt, entry.WeightKg, entry.IdealWeightKg, entry.HeightCm, entry.Sex, entry.Job);
    }
}
