using Dr.NutrizioNino.Api.Infrastructure;
using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Dr.NutrizioNino.Api.Services;

/// <summary>
/// Misure casalinghe di alimenti e ricette. Autorizzazione = regola di modifica della sorgente: con proprietario solo
/// il proprietario, senza proprietario (catalogo) qualunque utente autenticato. La lettura è aperta agli autenticati.
/// </summary>
public class PortionMeasureService(DrRepository repository, TimeProvider timeProvider, ILogger<PortionMeasureService> logger)
{
    /// <summary>Misure dell'alimento; null se l'alimento non esiste.</summary>
    public async Task<IList<PortionMeasureDto>?> GetForFoodAsync(Guid foodId, CancellationToken ct) =>
        (await repository.GetFoodSourceInfoAsync(foodId, ct).ConfigureAwait(false)).Exists
            ? await repository.GetMeasuresAsync(foodId, null, ct).ConfigureAwait(false)
            : null;

    /// <summary>Misure della ricetta; null se la ricetta non esiste.</summary>
    public async Task<IList<PortionMeasureDto>?> GetForRecipeAsync(Guid recipeId, CancellationToken ct) =>
        (await repository.GetRecipeSourceInfoAsync(recipeId, ct).ConfigureAwait(false)).Exists
            ? await repository.GetMeasuresAsync(null, recipeId, ct).ConfigureAwait(false)
            : null;

    public async Task<PortionMeasureResult> CreateForFoodAsync(Guid foodId, PortionMeasureRequest request, Guid callerId, CancellationToken ct) =>
        await CreateAsync(foodId, null, request, callerId, ct).ConfigureAwait(false);

    public async Task<PortionMeasureResult> CreateForRecipeAsync(Guid recipeId, PortionMeasureRequest request, Guid callerId, CancellationToken ct) =>
        await CreateAsync(null, recipeId, request, callerId, ct).ConfigureAwait(false);

    public async Task<PortionMeasureResult> UpdateAsync(Guid id, PortionMeasureRequest request, Guid callerId, CancellationToken ct)
    {
        var measure = await repository.GetMeasureTrackedAsync(id, ct).ConfigureAwait(false);
        if (measure is null)
        {
            return new PortionMeasureResult(PortionMeasureStatus.NotFound);
        }

        var denied = await CheckSourceAsync(measure.FoodId, measure.RecipeId, callerId, ct).ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        var name = request.Name.Trim();
        if (await repository.MeasureNameTakenAsync(measure.FoodId, measure.RecipeId, name, id, ct).ConfigureAwait(false))
        {
            return new PortionMeasureResult(PortionMeasureStatus.DuplicateName);
        }

        measure.Name = name;
        measure.Grams = request.Grams;
        measure.DisplayOrder = request.DisplayOrder;
        measure.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        try
        {
            await repository.SaveMeasureChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (DrRepository.IsMeasureNameConflict(ex))
        {
            // Stesso nome inserito in parallelo: l'indice univoco vince, come il controllo applicativo
            return new PortionMeasureResult(PortionMeasureStatus.DuplicateName);
        }

        logger.LogInformation("Measure updated: {MeasureId} ({FoodId} / {RecipeId})", id, measure.FoodId, measure.RecipeId);
        return new PortionMeasureResult(PortionMeasureStatus.Ok, ToDto(measure));
    }

    public async Task<PortionMeasureResult> DeleteAsync(Guid id, Guid callerId, CancellationToken ct)
    {
        var measure = await repository.GetMeasureTrackedAsync(id, ct).ConfigureAwait(false);
        if (measure is null)
        {
            return new PortionMeasureResult(PortionMeasureStatus.NotFound);
        }

        var denied = await CheckSourceAsync(measure.FoodId, measure.RecipeId, callerId, ct).ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        await repository.DeleteMeasureAsync(measure.Id, timeProvider.GetUtcNow().UtcDateTime, ct).ConfigureAwait(false);
        logger.LogInformation("Measure deleted: {MeasureId} ({FoodId} / {RecipeId})", id, measure.FoodId, measure.RecipeId);
        return new PortionMeasureResult(PortionMeasureStatus.Ok);
    }

    private async Task<PortionMeasureResult> CreateAsync(Guid? foodId, Guid? recipeId, PortionMeasureRequest request, Guid callerId, CancellationToken ct)
    {
        var denied = await CheckSourceAsync(foodId, recipeId, callerId, ct).ConfigureAwait(false);
        if (denied is not null)
        {
            return denied;
        }

        var name = request.Name.Trim();
        if (await repository.MeasureNameTakenAsync(foodId, recipeId, name, null, ct).ConfigureAwait(false))
        {
            return new PortionMeasureResult(PortionMeasureStatus.DuplicateName);
        }

        var measure = new PortionMeasure
        {
            Id = Guid.NewGuid(),
            FoodId = foodId,
            RecipeId = recipeId,
            Name = name,
            Grams = request.Grams,
            DisplayOrder = request.DisplayOrder,
            UpdatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        try
        {
            await repository.AddMeasureAsync(measure, ct).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (DrRepository.IsMeasureNameConflict(ex))
        {
            return new PortionMeasureResult(PortionMeasureStatus.DuplicateName);
        }

        logger.LogInformation("Measure created: {MeasureId} ({FoodId} / {RecipeId})", measure.Id, foodId, recipeId);
        return new PortionMeasureResult(PortionMeasureStatus.Ok, ToDto(measure));
    }

    // Null = autorizzato; altrimenti l'esito da restituire (sorgente assente o proprietario diverso)
    private async Task<PortionMeasureResult?> CheckSourceAsync(Guid? foodId, Guid? recipeId, Guid callerId, CancellationToken ct)
    {
        var info = foodId is { } id
            ? await repository.GetFoodSourceInfoAsync(id, ct).ConfigureAwait(false)
            : await repository.GetRecipeSourceInfoAsync(recipeId!.Value, ct).ConfigureAwait(false);

        if (!info.Exists)
        {
            return new PortionMeasureResult(PortionMeasureStatus.NotFound);
        }

        return info.OwnerId is { } owner && owner != callerId
            ? new PortionMeasureResult(PortionMeasureStatus.Forbidden)
            : null;
    }

    private static PortionMeasureDto ToDto(PortionMeasure m) => new(m.Id, m.Name, m.Grams, m.DisplayOrder);
}
