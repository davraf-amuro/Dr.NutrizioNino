using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la forma di una voce di diario (POST), prima di qualsiasi accesso ai dati. Sul web l'id è facoltativo.</summary>
public class DiaryEntryRequestValidator(TimeProvider timeProvider) : IValidator<DiaryEntryRequest>
{
    // Limiti: FoodDiaryEntries.FoodName nvarchar(100), Grams decimal(7,1).
    public const int MaxFoodNameLength = 100;
    private const int GramsDecimals = 1;
    private const int MeasureQuantityDecimals = 2;

    // Tolleranza sull'orologio del telefono: una voce non può stare più di un giorno nel futuro.
    private static readonly TimeSpan _maxFutureOffset = TimeSpan.FromDays(1);

    /// <summary>Con true l'id è obbligatorio (endpoint di servizio: lo genera il telefono per l'idempotenza).</summary>
    protected virtual bool IdRequired => false;

    public ValidationResult Validate(DiaryEntryRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.Id == Guid.Empty || (IdRequired && input.Id is null))
        {
            errors["id"] = [IdRequired ? "id is required." : "id must be a valid guid or omitted."];
        }

        if (input.EatenAt == default)
        {
            errors["eatenAt"] = ["eatenAt is required (ISO 8601 with offset)."];
        }
        else if (input.EatenAt > timeProvider.GetUtcNow() + _maxFutureOffset)
        {
            errors["eatenAt"] = ["eatenAt cannot be more than one day in the future."];
        }

        // Con una misura i grammi li calcola il server: quelli inviati sono ignorati. Senza misura sono obbligatori.
        if (input.MeasureId is null)
        {
            if (input.Grams is null)
            {
                errors["grams"] = ["grams is required when no measure is given."];
            }
            else
            {
                AddGramsError(errors, input.Grams.Value);
            }
        }

        var name = input.FoodName?.Trim();
        if (input.FoodId == Guid.Empty)
        {
            errors["foodId"] = ["foodId must be a valid guid or omitted."];
        }
        else if (input.FoodId is null && input.RecipeId is null && string.IsNullOrEmpty(name))
        {
            errors["foodName"] = ["foodName is required when neither foodId nor recipeId is given."];
        }

        AddSourceAndMeasureErrors(errors, input.FoodId, input.RecipeId, input.MeasureId, input.MeasureQuantity, requireSourceForMeasure: true);

        if (name is { Length: > MaxFoodNameLength })
        {
            errors["foodName"] = [$"foodName must be at most {MaxFoodNameLength} characters."];
        }

        if (input.SectionId == Guid.Empty)
        {
            errors["sectionId"] = ["sectionId must be a valid guid or omitted."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    /// <summary>
    /// Regole comuni di sorgente e misura: foodId e recipeId mutuamente esclusivi, guid validi, misura con quantità
    /// (0 &lt; q &le; 100) e viceversa. Con <paramref name="requireSourceForMeasure"/> la misura richiede una sorgente
    /// (creazione); in correzione o sync la sorgente può essere quella già registrata.
    /// </summary>
    internal static void AddSourceAndMeasureErrors(
        Dictionary<string, string[]> errors, Guid? foodId, Guid? recipeId, Guid? measureId, decimal? measureQuantity, bool requireSourceForMeasure, bool quantityNeedsMeasureId = true)
    {
        if (foodId is not null && recipeId is not null)
        {
            errors["recipeId"] = ["foodId and recipeId are mutually exclusive."];
        }
        else if (recipeId == Guid.Empty)
        {
            errors["recipeId"] = ["recipeId must be a valid guid or omitted."];
        }

        if (measureId == Guid.Empty)
        {
            errors["measureId"] = ["measureId must be a valid guid or omitted."];
        }
        else if (measureId is not null && measureQuantity is null)
        {
            errors["measureQuantity"] = ["measureQuantity is required with measureId."];
        }
        else if (measureId is not null && requireSourceForMeasure && foodId is null && recipeId is null)
        {
            errors["measureId"] = ["measureId requires foodId or recipeId."];
        }
        else if (measureId is null && measureQuantity is not null && quantityNeedsMeasureId)
        {
            errors["measureId"] = ["measureId is required with measureQuantity."];
        }

        if (measureQuantity is { } quantity
            && (quantity <= 0 || Math.Round(quantity, MeasureQuantityDecimals) <= 0 || quantity > MeasureLimits.MaxMeasureQuantity))
        {
            errors["measureQuantity"] = [$"measureQuantity must be greater than 0 and at most {MeasureLimits.MaxMeasureQuantity:0}."];
        }
    }

    internal static void AddGramsError(Dictionary<string, string[]> errors, decimal grams)
    {
        if (grams <= 0 || Math.Round(grams, GramsDecimals) <= 0 || grams > MeasureLimits.MaxGrams)
        {
            errors["grams"] = [$"grams must be greater than 0 and at most {MeasureLimits.MaxGrams:0}."];
        }
    }
}

/// <summary>Variante per l'endpoint di servizio: l'id, generato dal telefono, è obbligatorio.</summary>
public sealed class ServiceDiaryEntryRequestValidator(TimeProvider timeProvider) : DiaryEntryRequestValidator(timeProvider)
{
    protected override bool IdRequired => true;
}
