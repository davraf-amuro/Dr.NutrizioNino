using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>Scheda energetica: calcolo dalle misurazioni, scheda corrente con previsione, cambio di ritmo.</summary>
public class EnergyCardService(
    DrNutrizioNinoContext context, NutritionalTargetService targets, TimeProvider timeProvider, ILogger<EnergyCardService> logger)
{
    /// <summary>Ultima scheda dell'utente e dati mancanti nell'ultima misurazione.</summary>
    public async Task<EnergyCardStateDto> GetStateAsync(Guid userId, CancellationToken ct = default)
    {
        var card = await GetLatestAsync(userId, ct);
        var entry = await GetLatestEntryAsync(userId, ct);
        var missing = entry is null
            ? [EnergyCardMissing.Measurement]
            : Missing(entry, await GetBirthDateAsync(userId, ct));

        return new EnergyCardStateDto(card is null ? null : ToDto(card), missing);
    }

    /// <summary>Ultima scheda calcolata, null se non esiste.</summary>
    public async Task<EnergyCard?> GetLatestAsync(Guid userId, CancellationToken ct = default) =>
        // Leggo da DB la scheda più recente dell'utente
        await context.EnergyCards!
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ComputedAt)
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Ricalcola la scheda sull'ultima misurazione con il ritmo indicato. Se mancano dati non scrive nulla:
    /// lo stato restituito li elenca. L'obiettivo nasce dalla scheda solo se l'utente non ne ha ancora uno.
    /// </summary>
    public async Task<EnergyCardStateDto> SetPaceAsync(Guid userId, string pace, CancellationToken ct = default)
    {
        var entry = await GetLatestEntryAsync(userId, ct);
        if (entry is not null && await StageForEntryAsync(entry, pace, ct) is { } card)
        {
            await targets.StageFromEnergyCardIfMissingAsync(userId, card, ct);

            // Scrivo su DB la scheda ricalcolata ed eventualmente il primo obiettivo
            await context.SaveChangesAsync(ct);
        }

        return await GetStateAsync(userId, ct);
    }

    /// <summary>
    /// Calcola la scheda per la misurazione e la accoda al context senza salvare. Senza ritmo esplicito usa quello
    /// dell'ultima scheda, o lo standard. Null se manca un dato: mai un'età fittizia.
    /// </summary>
    public async Task<EnergyCard?> StageForEntryAsync(UserProfileEntry entry, string? pace, CancellationToken ct = default)
    {
        var birthDate = await GetBirthDateAsync(entry.UserId, ct);
        var missing = Missing(entry, birthDate);
        if (missing.Count > 0)
        {
            logger.LogInformation("Scheda energetica non generata per la misurazione {ProfileEntryId}: mancano {MissingData}", entry.Id, missing);
            return null;
        }

        var chosenPace = pace ?? (await GetLatestAsync(entry.UserId, ct))?.Pace ?? EnergyPace.Standard;
        var age = EnergyFormula.AgeYears(birthDate, UserDay.Today(timeProvider));
        var result = EnergyFormula.Compute(
            entry.WeightKg!.Value, entry.IdealWeightKg!.Value, entry.HeightCm!.Value, age, entry.Sex!,
            EnergyFormula.ActivityFactor(entry.Job)!.Value, EnergyPace.DeficitPct(chosenPace)!.Value);

        var card = new EnergyCard
        {
            Id = Guid.NewGuid(),
            UserId = entry.UserId,
            ProfileEntryId = entry.Id,
            WeightKg = entry.WeightKg.Value,
            IdealWeightKg = entry.IdealWeightKg.Value,
            HeightCm = entry.HeightCm.Value,
            Sex = entry.Sex!,
            AgeYears = age,
            ActivityCode = entry.Job!,
            ActivityFactor = result.ActivityFactor,
            Pace = chosenPace,
            DeficitPct = result.DeficitPct,
            BmrKcal = result.BmrKcal,
            TdeeKcal = result.TdeeKcal,
            Kcal = result.Kcal,
            CarbsG = result.CarbsG,
            ProteinG = result.ProteinG,
            FiberG = result.FiberG,
            FatG = result.FatG,
            FormulaVersion = EnergyFormula.CurrentFormulaVersion,
            ComputedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        // Accodo la scheda al context: viene scritta a DB dal SaveChanges del chiamante
        context.EnergyCards!.Add(card);
        return card;
    }

    /// <summary>DTO con previsione (dalla data della scheda) e avvisi non bloccanti.</summary>
    public static EnergyCardDto ToDto(EnergyCard card)
    {
        var forecast = WeightForecast.Estimate(card.WeightKg, card.IdealWeightKg, card.TdeeKcal, card.Kcal, UserDay.FromUtc(card.ComputedAt));

        var warnings = new List<string>();
        if (card.Kcal < EnergyFormula.KcalMinWarning)
        {
            warnings.Add(EnergyCardWarning.KcalBelowMinimum);
        }

        if (EnergyFormula.IsUnderweight(card.IdealWeightKg, card.HeightCm))
        {
            warnings.Add(EnergyCardWarning.IdealWeightUnderweight);
        }

        return new EnergyCardDto(
            card.Id, card.ComputedAt, card.WeightKg, card.IdealWeightKg, card.AgeYears, card.ActivityCode, card.ActivityFactor,
            card.Pace, card.DeficitPct, card.BmrKcal, card.TdeeKcal, card.Kcal, card.CarbsG, card.ProteinG, card.FiberG, card.FatG,
            forecast is { } f ? new WeightForecastDto(f.Earliest, f.Latest) : null,
            warnings);
    }

    private async Task<UserProfileEntry?> GetLatestEntryAsync(Guid userId, CancellationToken ct) =>
        // Leggo da DB l'ultima misurazione dell'utente
        await context.UserProfileEntries!
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.RecordedAt)
            .FirstOrDefaultAsync(ct);

    private async Task<DateOnly> GetBirthDateAsync(Guid userId, CancellationToken ct) =>
        // Leggo da DB la sola data di nascita (default 0001-01-01 = mai inserita)
        await context.Users.Where(u => u.Id == userId).Select(u => u.DateOfBirth).FirstOrDefaultAsync(ct);

    private List<string> Missing(UserProfileEntry entry, DateOnly birthDate)
    {
        var missing = new List<string>();
        AddIf(entry.WeightKg is null, EnergyCardMissing.WeightKg);
        AddIf(entry.IdealWeightKg is null, EnergyCardMissing.IdealWeightKg);
        AddIf(entry.HeightCm is null, EnergyCardMissing.HeightCm);
        AddIf(entry.Sex is null, EnergyCardMissing.Sex);
        AddIf(EnergyFormula.ActivityFactor(entry.Job) is null, EnergyCardMissing.Activity);

        if (birthDate == default)
        {
            missing.Add(EnergyCardMissing.BirthDate);
        }
        else
        {
            var age = EnergyFormula.AgeYears(birthDate, UserDay.Today(timeProvider));
            AddIf(age is < EnergyFormula.MinAgeYears or > EnergyFormula.MaxAgeYears, EnergyCardMissing.AgeNotSupported);
        }

        return missing;

        void AddIf(bool condition, string code)
        {
            if (condition)
            {
                missing.Add(code);
            }
        }
    }
}
