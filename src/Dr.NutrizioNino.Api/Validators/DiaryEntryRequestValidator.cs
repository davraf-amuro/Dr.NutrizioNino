using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la forma di una voce di diario (POST), prima di qualsiasi accesso ai dati. Sul web l'id è facoltativo.</summary>
public class DiaryEntryRequestValidator(TimeProvider timeProvider) : IValidator<DiaryEntryRequest>
{
    // Limiti: FoodDiaryEntries.FoodName nvarchar(100), Grams decimal(7,1).
    public const int MaxFoodNameLength = 100;
    public const decimal MaxGrams = 5000m;
    private const int GramsDecimals = 1;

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

        AddGramsError(errors, input.Grams);

        var name = input.FoodName?.Trim();
        if (input.FoodId == Guid.Empty)
        {
            errors["foodId"] = ["foodId must be a valid guid or omitted."];
        }
        else if (input.FoodId is null && string.IsNullOrEmpty(name))
        {
            errors["foodName"] = ["foodName is required when foodId is missing."];
        }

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

    internal static void AddGramsError(Dictionary<string, string[]> errors, decimal grams)
    {
        if (grams <= 0 || Math.Round(grams, GramsDecimals) <= 0 || grams > MaxGrams)
        {
            errors["grams"] = [$"grams must be greater than 0 and at most {MaxGrams:0}."];
        }
    }
}

/// <summary>Variante per l'endpoint di servizio: l'id, generato dal telefono, è obbligatorio.</summary>
public sealed class ServiceDiaryEntryRequestValidator(TimeProvider timeProvider) : DiaryEntryRequestValidator(timeProvider)
{
    protected override bool IdRequired => true;
}
