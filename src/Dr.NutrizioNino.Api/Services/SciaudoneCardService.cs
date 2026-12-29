using Dr.NutrizioNino.Api.Helpers;
using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto.Auth;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>Application service della scheda Sciaudone: la genera dalle misurazioni e ne espone corrente e storico.</summary>
public class SciaudoneCardService(DrNutrizioNinoContext context, ILogger<SciaudoneCardService> logger)
{
    /// <summary>Ultima scheda calcolata dell'utente, null se non ne esiste nessuna.</summary>
    public async Task<SciaudoneCardDto?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Leggo da DB la scheda più recente dell'utente; rapporti e avvisi si calcolano in memoria
        var card = await context.SciaudoneCards!
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ComputedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return card is null ? null : ToDto(card);
    }

    /// <summary>Storico completo delle schede dell'utente, dalla più recente.</summary>
    public async Task<IList<SciaudoneCardDto>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Leggo da DB tutte le schede dell'utente in ordine cronologico inverso
        var cards = await context.SciaudoneCards!
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ComputedAt)
            .ToListAsync(cancellationToken);

        return cards.Select(ToDto).ToList();
    }

    /// <summary>
    /// Calcola la scheda per la misurazione e la accoda al context, senza salvare:
    /// il <c>SaveChanges</c> resta al chiamante, così misurazione e scheda sono atomiche.
    /// Tutte le voci si calcolano sul peso ideale; servono peso ideale e altezza, il peso attuale
    /// si copia solo se presente. Ritorna null se manca il peso ideale o l'altezza.
    /// </summary>
    public SciaudoneCard? StageForEntry(UserProfileEntry entry)
    {
        if (entry.IdealWeightKg is not { } idealWeightKg || entry.HeightCm is null)
        {
            logger.LogInformation("Scheda Sciaudone non generata per la misurazione {ProfileEntryId}: peso ideale o altezza mancante", entry.Id);
            return null;
        }

        var kcal = SciaudoneFormula.Kcal(idealWeightKg);
        var proteinG = SciaudoneFormula.ProteinGrams(idealWeightKg);
        var fatG = SciaudoneFormula.FatGrams(idealWeightKg);

        var card = new SciaudoneCard
        {
            Id = Guid.NewGuid(),
            UserId = entry.UserId,
            ProfileEntryId = entry.Id,
            WeightKg = entry.WeightKg,
            IdealWeightKg = idealWeightKg,
            Kcal = kcal,
            ProteinG = proteinG,
            FatG = fatG,
            FiberG = SciaudoneFormula.FiberGrams(kcal),
            CarbsG = SciaudoneFormula.CarbGrams(kcal),
            CarbsResidualG = SciaudoneFormula.CarbGramsResidual(kcal, proteinG, fatG),
            FormulaVersion = SciaudoneFormula.CurrentFormulaVersion,
            ComputedAt = DateTime.UtcNow
        };

        // Accodo la scheda al context: viene scritta a DB dal SaveChanges del chiamante
        context.SciaudoneCards!.Add(card);

        return card;
    }

    /// <summary>
    /// Converte una scheda già calcolata nel DTO di risposta, con i rapporti informativi
    /// (carboidrati e grassi in g/kg del peso di calcolo, quota kcal dei grassi) e gli avvisi non bloccanti.
    /// Peso di calcolo: ideale dalla versione 3, attuale nelle schede precedenti.
    /// </summary>
    public static SciaudoneCardDto ToDto(SciaudoneCard card)
    {
        var referenceWeightKg = card.FormulaVersion >= SciaudoneFormula.IdealWeightFormulaVersion
            ? card.IdealWeightKg
            : card.WeightKg;
        var carbsG = card.CarbsResidualG ?? card.CarbsG;
        var fatGPerKg = SciaudoneFormula.GramsPerKg(card.FatG, referenceWeightKg);
        var fatKcalShare = SciaudoneFormula.FatKcalShare(card.FatG, card.Kcal);

        var warnings = new List<string>();
        if (fatKcalShare < SciaudoneFormula.FatMinKcalShare)
        {
            warnings.Add(SciaudoneCardWarning.FatBelowKcalShare);
        }

        if (fatGPerKg < SciaudoneFormula.FatMinGramsPerKg)
        {
            warnings.Add(SciaudoneCardWarning.FatBelowGramsPerKg);
        }

        if (card.Kcal < SciaudoneFormula.KcalMinWarning)
        {
            warnings.Add(SciaudoneCardWarning.KcalBelowMinimum);
        }

        return new SciaudoneCardDto(
            card.Id, card.ProfileEntryId, card.ComputedAt, card.WeightKg, card.IdealWeightKg,
            card.Kcal, card.ProteinG, card.FatG, card.FiberG, card.CarbsG,
            card.CarbsResidualG, card.FormulaVersion,
            SciaudoneFormula.GramsPerKg(carbsG, referenceWeightKg), fatGPerKg, fatKcalShare,
            warnings);
    }
}
