using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida l'obiettivo giornaliero inserito a mano prima della scrittura.</summary>
public class SetNutritionalTargetDtoValidator : IValidator<SetNutritionalTargetDto>
{
    // Tetto plausibile per le kcal giornaliere: oltre è un errore di digitazione
    private const decimal MaxKcal = 10000m;

    // Tetto plausibile per i grammi giornalieri di un macronutriente
    private const decimal MaxGrams = 1000m;

    /// <summary>Ogni valore è opzionale: se presente deve essere positivo ed entro il tetto plausibile.</summary>
    public ValidationResult Validate(SetNutritionalTargetDto input)
    {
        var errors = new Dictionary<string, string[]>();

        AddIfOutOfRange(errors, "kcalTarget", input.KcalTarget, MaxKcal, "kcal");
        AddIfOutOfRange(errors, "carbsTarget", input.CarbsTarget, MaxGrams, "g");
        AddIfOutOfRange(errors, "proteinTarget", input.ProteinTarget, MaxGrams, "g");
        AddIfOutOfRange(errors, "fiberTarget", input.FiberTarget, MaxGrams, "g");
        AddIfOutOfRange(errors, "fatTarget", input.FatTarget, MaxGrams, "g");

        return errors.Count == 0
            ? ValidationResult.Success()
            : ValidationResult.Failure(errors);
    }

    private static void AddIfOutOfRange(Dictionary<string, string[]> errors, string field, decimal? value, decimal max, string unit)
    {
        if (value is { } amount && (amount <= 0 || amount > max))
        {
            errors[field] = [$"Il valore deve essere maggiore di zero e non superiore a {max:0} {unit}."];
        }
    }
}
