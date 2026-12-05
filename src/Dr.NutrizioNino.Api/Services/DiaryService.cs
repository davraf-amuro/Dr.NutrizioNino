using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Diario alimentare: registrazione idempotente delle voci (telefono via servizio, web), correzioni,
/// riconciliazione delle voci provvisorie e totali giornalieri. Le letture sono in serie: un solo DbContext per scope.
/// </summary>
public class DiaryService(
    DrRepository repository,
    DailySimulationSectionService sections,
    NutritionalTargetService targets,
    TimeProvider timeProvider,
    ILogger<DiaryService> logger)
{
    private const int GramsDecimals = 1;

    /// <summary>
    /// Registra una voce. Idempotente sull'id: se esiste già (stesso utente) non scrive nulla e restituisce
    /// <c>Created = false</c>. Un id già usato da un altro utente è un conflitto.
    /// </summary>
    public async Task<DiaryEntryCreatedDto> AddEntryAsync(DiaryEntryRequest request, Guid userId, string source, CancellationToken ct)
    {
        var id = request.Id ?? Guid.NewGuid();

        // Ritentativo dal telefono: la voce c'è già, non si duplica.
        var existing = await repository.FindDiaryEntryAsync(id, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            if (existing.UserId != userId)
            {
                throw new DiaryException("Entry id already in use.", StatusCodes.Status409Conflict);
            }

            return new DiaryEntryCreatedDto(id, Created: false);
        }

        var (foodId, foodName) = await ResolveFoodAsync(request.FoodId, request.FoodName, userId, ct).ConfigureAwait(false);
        var sectionId = await ResolveSectionAsync(request.SectionId, request.EatenAt, ct).ConfigureAwait(false);

        var entry = new FoodDiaryEntry
        {
            Id = id,
            UserId = userId,
            EatenAt = request.EatenAt,
            SectionId = sectionId,
            FoodId = foodId,
            FoodName = foodName,
            Grams = Math.Round(request.Grams, GramsDecimals),
            Source = source,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };

        await repository.AddDiaryEntryAsync(entry, ct).ConfigureAwait(false);
        logger.LogInformation(
            "Diary entry added: {EntryId} (Source {Source}, FoodId {FoodId}, provisional {IsProvisional})",
            id, source, foodId, foodId is null);
        return new DiaryEntryCreatedDto(id, Created: true);
    }

    /// <summary>
    /// Corregge una voce dell'utente; null se non è sua. Impostare <c>FoodId</c> su una voce provvisoria la riconcilia:
    /// il nome diventa quello dell'alimento.
    /// </summary>
    public async Task<DiaryEntryDto?> UpdateEntryAsync(Guid id, DiaryEntryUpdateRequest request, Guid userId, CancellationToken ct)
    {
        var entry = await repository.GetDiaryEntryTrackedAsync(id, userId, ct).ConfigureAwait(false);
        if (entry is null)
        {
            return null;
        }

        var wasProvisional = entry.FoodId is null;

        if (request.FoodId is { } foodId)
        {
            var name = await repository.GetVisibleFoodNameAsync(foodId, userId, ct).ConfigureAwait(false)
                ?? throw new DiaryException($"Food {foodId} not found.");
            entry.FoodId = foodId;
            entry.FoodName = name;
        }
        else if (request.FoodName is not null)
        {
            // Il testo libero si corregge solo su una voce provvisoria: una voce con alimento cambia con foodId.
            if (!wasProvisional)
            {
                throw new DiaryException("To change the food of a resolved entry pass foodId.");
            }

            entry.FoodName = request.FoodName.Trim();
        }

        if (request.Grams is { } grams)
        {
            entry.Grams = Math.Round(grams, GramsDecimals);
        }

        if (request.EatenAt is { } eatenAt)
        {
            entry.EatenAt = eatenAt;
        }

        if (request.SectionId is { } sectionId)
        {
            entry.SectionId = await ResolveSectionAsync(sectionId, entry.EatenAt, ct).ConfigureAwait(false);
        }

        await repository.SaveDiaryChangesAsync(ct).ConfigureAwait(false);
        logger.LogInformation(
            "Diary entry updated: {EntryId} (reconciled {Reconciled})",
            id, wasProvisional && entry.FoodId is not null);
        return await repository.GetDiaryEntryDtoAsync(id, userId, ct).ConfigureAwait(false);
    }

    public async Task<bool> DeleteEntryAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var deleted = await repository.DeleteDiaryEntryAsync(id, userId, ct).ConfigureAwait(false);
        if (deleted)
        {
            logger.LogInformation("Diary entry deleted: {EntryId}", id);
        }

        return deleted;
    }

    public async Task<IList<DiaryEntryDto>> GetDayAsync(Guid userId, DateOnly day, CancellationToken ct) =>
        await repository.GetDiaryDayAsync(userId, day, ct).ConfigureAwait(false);

    public async Task<IList<DiaryEntryDto>> GetUnresolvedAsync(Guid userId, CancellationToken ct) =>
        await repository.GetUnresolvedDiaryAsync(userId, ct).ConfigureAwait(false);

    /// <summary>Totali del giorno dalla vista e fabbisogno dell'utente (nullo se non impostato).</summary>
    public async Task<DiaryTotalsDto> GetTotalsAsync(Guid userId, DateOnly day, CancellationToken ct)
    {
        var rows = await repository.GetDiaryTotalsAsync(userId, day, ct).ConfigureAwait(false);
        var totals = rows.Select(r => r with { Total = Math.Round(r.Total, FoodDraftCalculator.StoredDecimals) }).ToList();

        var target = await targets.GetAsync(userId, ct).ConfigureAwait(false);
        var targetDto = target is null
            ? null
            : new DiaryTargetDto(target.KcalTarget, target.CarbsTarget, target.ProteinTarget, target.FatTarget);

        return new DiaryTotalsDto(day, totals, targetDto);
    }

    /// <summary>Elenchi di scelta per il telefono: alimenti visibili al proprietario.</summary>
    public async Task<IList<FoodLookupDto>> GetFoodLookupsAsync(Guid ownerId, CancellationToken ct) =>
        await repository.GetFoodLookupsAsync(ownerId, ct).ConfigureAwait(false);

    /// <summary>Sezioni attive in ordine di visualizzazione, per il telefono.</summary>
    public async Task<IList<NamedLookupDto>> GetSectionLookupsAsync(CancellationToken ct) =>
        (await sections.GetActiveAsync(ct).ConfigureAwait(false))
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new NamedLookupDto(s.Id, s.Name))
            .ToList();

    // Con foodId il nome si prende dal DB (e l'alimento deve essere visibile); senza, la voce è provvisoria con testo libero.
    private async Task<(Guid? FoodId, string FoodName)> ResolveFoodAsync(Guid? foodId, string? foodName, Guid userId, CancellationToken ct)
    {
        if (foodId is { } id)
        {
            var name = await repository.GetVisibleFoodNameAsync(id, userId, ct).ConfigureAwait(false)
                ?? throw new DiaryException($"Food {id} not found.");
            return (id, name);
        }

        return (null, foodName!.Trim());
    }

    // Sezione esplicita: deve esistere. Altrimenti si deduce dall'ora locale (offset del dispositivo) con gli orari
    // di inizio delle sezioni attive (SectionClock); nessuna sezione con orario → voce senza sezione.
    internal async Task<Guid?> ResolveSectionAsync(Guid? sectionId, DateTimeOffset eatenAt, CancellationToken ct)
    {
        if (sectionId is { } id)
        {
            return await repository.DiarySectionExistsAsync(id, ct).ConfigureAwait(false)
                ? id
                : throw new DiaryException($"Section {id} not found.");
        }

        var active = await sections.GetActiveAsync(ct).ConfigureAwait(false);
        return SectionClock.Pick(active, TimeOnly.FromDateTime(eatenAt.DateTime))?.Id;
    }
}
