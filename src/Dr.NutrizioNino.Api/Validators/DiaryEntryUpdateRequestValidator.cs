using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la correzione di una voce di diario (PUT): ogni campo presente deve essere valido.</summary>
public class DiaryEntryUpdateRequestValidator(TimeProvider timeProvider) : IValidator<DiaryEntryUpdateRequest>
{
    // Stessa tolleranza della creazione.
    private static readonly TimeSpan _maxFutureOffset = TimeSpan.FromDays(1);

    public ValidationResult Validate(DiaryEntryUpdateRequest input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.FoodId == Guid.Empty)
        {
            errors["foodId"] = ["foodId must be a valid guid or omitted."];
        }

        if (input.FoodName is not null)
        {
            var name = input.FoodName.Trim();
            if (name.Length is 0 or > DiaryEntryRequestValidator.MaxFoodNameLength)
            {
                errors["foodName"] = [$"foodName must be 1-{DiaryEntryRequestValidator.MaxFoodNameLength} characters."];
            }
        }

        if (input.Grams is { } grams)
        {
            DiaryEntryRequestValidator.AddGramsError(errors, grams);
        }

        // In correzione la sorgente può essere quella già registrata; measureQuantity da sola cambia la quantità della misura attuale
        DiaryEntryRequestValidator.AddSourceAndMeasureErrors(
            errors, input.FoodId, input.RecipeId, input.MeasureId, input.MeasureQuantity, requireSourceForMeasure: false, quantityNeedsMeasureId: false);

        if (input.SectionId == Guid.Empty)
        {
            errors["sectionId"] = ["sectionId must be a valid guid or omitted."];
        }

        if (input.EatenAt is { } eatenAt && (eatenAt == default || eatenAt > timeProvider.GetUtcNow() + _maxFutureOffset))
        {
            errors["eatenAt"] = ["eatenAt must be a valid date, at most one day in the future."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
