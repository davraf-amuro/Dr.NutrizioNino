using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la forma di una bozza alimento ricevuta via MCP, prima di qualsiasi accesso ai dati.</summary>
public class FoodDraftValidator : IValidator<FoodDraft>
{
    // Limiti delle colonne Foods.Name e Foods.Barcode (nvarchar(50)).
    private const int MaxNameLength = 50;
    private const int MaxBarcodeLength = 50;
    private const int MaxNutrients = 60;
    private const decimal MaxServingSize = 10000m;
    private const decimal MaxLabelValue = 100000m;

    public ValidationResult Validate(FoodDraft input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.Name is not null && (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > MaxNameLength))
        {
            errors["name"] = [$"Name must be 1-{MaxNameLength} characters."];
        }

        if (input.ReferenceUnit is not null && input.ReferenceUnit is not (FoodReferenceUnit.Grams or FoodReferenceUnit.Milliliters))
        {
            errors["referenceUnit"] = [$"referenceUnit must be '{FoodReferenceUnit.Grams}' or '{FoodReferenceUnit.Milliliters}'."];
        }

        var nutrients = input.Nutrients ?? [];
        if (nutrients.Count > 0 && input.Basis is null)
        {
            errors["basis"] = [$"basis is required with nutrients: '{NutrientBasis.Per100}' or '{NutrientBasis.PerServing}'."];
        }
        else if (input.Basis is not null && input.Basis is not (NutrientBasis.Per100 or NutrientBasis.PerServing))
        {
            errors["basis"] = [$"basis must be '{NutrientBasis.Per100}' or '{NutrientBasis.PerServing}'."];
        }

        if (input.Basis == NutrientBasis.PerServing && (input.ServingSize is not > 0 || input.ServingSize > MaxServingSize))
        {
            errors["servingSize"] = [$"servingSize must be greater than 0 and at most {MaxServingSize:0} with basis '{NutrientBasis.PerServing}'."];
        }

        if (nutrients.Count > MaxNutrients)
        {
            errors["nutrients"] = [$"At most {MaxNutrients} nutrients."];
        }

        if (nutrients.Any(n => string.IsNullOrWhiteSpace(n.Nutrient) || string.IsNullOrWhiteSpace(n.Unit)))
        {
            errors["nutrients.nutrient"] = ["Every nutrient needs a name and a unit."];
        }

        if (nutrients.Any(n => n.Value < 0 || n.Value > MaxLabelValue))
        {
            errors["nutrients.value"] = [$"Nutrient values must be between 0 and {MaxLabelValue:0}."];
        }

        if (input.Barcode is not null && (input.Barcode.Trim().Length > MaxBarcodeLength || !input.Barcode.Trim().All(char.IsLetterOrDigit)))
        {
            errors["barcode"] = [$"barcode must be letters or digits, max {MaxBarcodeLength} characters."];
        }

        if ((input.CategoryIds ?? []).Any(id => id == Guid.Empty) || (input.SupermarketIds ?? []).Any(id => id == Guid.Empty))
        {
            errors["ids"] = ["Category and supermarket ids must be valid."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
