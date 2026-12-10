using System.Globalization;
using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Parametri di un pull (<c>since</c>, <c>page</c>, <c>cursor</c>) così come arrivano dalla query string.</summary>
public sealed record SyncPullQuery(string? Since, int Page, string? Cursor = null)
{
    /// <summary>Tetto alla pagina richiesta: oltre non si arriverebbe mai con il volume dei dati di casa.</summary>
    public const int MaxPage = 100_000;

    /// <summary>Cursore keyset interpretato; null se assente o non valido (vedi il validatore). Se presente, <see cref="Page"/> è ignorato.</summary>
    public SyncCursor? CursorValue =>
        !string.IsNullOrWhiteSpace(Cursor) && SyncCursor.TryParse(Cursor, out var parsed) ? parsed : null;

    /// <summary>Interpreta <see cref="Since"/> come istante UTC; null se assente o non valido (vedi il validatore).</summary>
    public DateTime? SinceUtc =>
        string.IsNullOrWhiteSpace(Since)
            ? null
            : DateTimeOffset.TryParse(Since, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed.UtcDateTime
                : null;
}

/// <summary>Valida i parametri di un pull, prima di qualsiasi accesso ai dati.</summary>
public class SyncPullQueryValidator : IValidator<SyncPullQuery>
{
    public ValidationResult Validate(SyncPullQuery input)
    {
        var errors = new Dictionary<string, string[]>();

        if (!string.IsNullOrWhiteSpace(input.Since) && input.SinceUtc is null)
        {
            errors["since"] = ["since must be an ISO 8601 date-time (UTC, e.g. 2026-12-04T10:00:00Z)."];
        }

        if (!string.IsNullOrWhiteSpace(input.Cursor) && input.CursorValue is null)
        {
            errors["cursor"] = ["cursor must be the nextCursor value returned by the previous page (e.g. 2026-12-04T10:00:00.0000000Z|3f2b8c1e-0000-0000-0000-000000000001)."];
        }

        if (input.Page is < 0 or > SyncPullQuery.MaxPage)
        {
            errors["page"] = [$"page must be between 0 and {SyncPullQuery.MaxPage}."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>Valida la forma del batch di POST sync/diary (numero di voci); le singole voci le valida <see cref="SyncDiaryChangeValidator"/>.</summary>
public class SyncDiaryPushRequestValidator : IValidator<SyncDiaryPushRequest>
{
    public ValidationResult Validate(SyncDiaryPushRequest input)
    {
        var errors = new Dictionary<string, string[]>();
        var count = input?.Changes?.Count ?? 0;

        if (count == 0)
        {
            errors["changes"] = ["changes must contain at least one entry."];
        }
        else if (count > SyncLimits.MaxPushBatch)
        {
            errors["changes"] = [$"changes must contain at most {SyncLimits.MaxPushBatch} entries."];
        }
        else if (input!.Changes.Any(c => c is null))
        {
            errors["changes"] = ["changes cannot contain null entries."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>
/// Valida una singola voce di diario del batch. Una voce non valida non fa fallire il batch:
/// diventa un esito <c>rejected</c> con il motivo, e le altre voci proseguono.
/// </summary>
public class SyncDiaryChangeValidator(TimeProvider timeProvider) : IValidator<SyncDiaryChange>
{
    // Tolleranza sull'orologio del telefono: una voce non può stare più di un giorno nel futuro.
    private static readonly TimeSpan _maxFutureOffset = TimeSpan.FromDays(1);

    public ValidationResult Validate(SyncDiaryChange input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.Id == Guid.Empty)
        {
            errors["id"] = ["id is required."];
        }

        if (input.EatenAt == default)
        {
            errors["eatenAt"] = ["eatenAt is required (ISO 8601 with offset)."];
        }
        else if (input.EatenAt > timeProvider.GetUtcNow() + _maxFutureOffset)
        {
            errors["eatenAt"] = ["eatenAt cannot be more than one day in the future."];
        }

        if (input.ModifiedAt == default)
        {
            errors["modifiedAt"] = ["modifiedAt is required (UTC)."];
        }

        // Anche una cancellazione porta i grammi di una voce valida: il contratto è uno solo.
        // Con una misura i grammi li ricalcola il server, quelli inviati non contano.
        if (input.MeasureId is null)
        {
            DiaryEntryRequestValidator.AddGramsError(errors, input.Grams);
        }

        // Una voce di ricetta già esistente può arrivare senza FoodId né RecipeId (app vecchia): il nome serve comunque
        // (è quello mostrato), il server conserva la ricetta.
        var name = input.FoodName?.Trim();
        if (input.FoodId == Guid.Empty)
        {
            errors["foodId"] = ["foodId must be a valid guid or omitted."];
        }
        else if (input.FoodId is null && input.RecipeId is null && string.IsNullOrEmpty(name))
        {
            errors["foodName"] = ["foodName is required when neither foodId nor recipeId is given."];
        }

        DiaryEntryRequestValidator.AddSourceAndMeasureErrors(
            errors, input.FoodId, input.RecipeId, input.MeasureId, input.MeasureQuantity, requireSourceForMeasure: true);

        if (name is { Length: > SyncLimits.DiaryFoodNameMaxLength })
        {
            errors["foodName"] = [$"foodName must be at most {SyncLimits.DiaryFoodNameMaxLength} characters."];
        }

        if (input.SectionId == Guid.Empty)
        {
            errors["sectionId"] = ["sectionId must be a valid guid or omitted."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>Valida la forma del batch di POST sync/recipes (numero di ricette); le singole le valida <see cref="SyncRecipeCreateValidator"/>.</summary>
public class SyncRecipePushRequestValidator : IValidator<SyncRecipePushRequest>
{
    public ValidationResult Validate(SyncRecipePushRequest input)
    {
        var errors = new Dictionary<string, string[]>();
        var count = input?.Recipes?.Count ?? 0;

        if (count == 0)
        {
            errors["recipes"] = ["recipes must contain at least one recipe."];
        }
        else if (count > SyncLimits.MaxPushBatch)
        {
            errors["recipes"] = [$"recipes must contain at most {SyncLimits.MaxPushBatch} recipes."];
        }
        else if (input!.Recipes.Any(r => r is null))
        {
            errors["recipes"] = ["recipes cannot contain null entries."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}

/// <summary>Valida una singola ricetta del batch (stessi limiti del PUT di una ricetta); se non valida diventa un esito <c>rejected</c>.</summary>
public class SyncRecipeCreateValidator : IValidator<SyncRecipeCreate>
{
    public ValidationResult Validate(SyncRecipeCreate input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.Id == Guid.Empty)
        {
            errors["id"] = ["id is required."];
        }

        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors["name"] = ["name is required."];
        }
        else if (name.Length > SyncLimits.RecipeNameMaxLength)
        {
            errors["name"] = [$"name must be at most {SyncLimits.RecipeNameMaxLength} characters."];
        }

        var ingredients = input.Ingredients ?? [];
        if (ingredients.Count == 0)
        {
            errors["ingredients"] = ["at least one ingredient is required."];
        }
        else if (ingredients.Count > UpdateRecipeRequestValidator.MaxIngredients)
        {
            errors["ingredients"] = [$"at most {UpdateRecipeRequestValidator.MaxIngredients} ingredients are allowed."];
        }
        else if (ingredients.Any(i => i is null || i.FoodId == Guid.Empty))
        {
            errors["ingredients"] = ["every ingredient needs a valid foodId."];
        }
        else if (ingredients.Select(i => i.FoodId).Distinct().Count() != ingredients.Count)
        {
            errors["ingredients"] = ["the same food cannot appear twice."];
        }
        else if (ingredients.Any(i => i.QuantityGrams <= 0 || i.QuantityGrams > UpdateRecipeRequestValidator.MaxGrams))
        {
            errors["ingredients"] = [$"quantityGrams must be greater than 0 and at most {UpdateRecipeRequestValidator.MaxGrams}."];
        }
        else if (ingredients.Sum(i => i.QuantityGrams) > UpdateRecipeRequestValidator.MaxGrams)
        {
            errors["ingredients"] = [$"the total weight must be at most {UpdateRecipeRequestValidator.MaxGrams} g."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
