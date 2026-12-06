using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>
/// Valida gli argomenti del tool MCP create_recipe prima di qualsiasi accesso ai dati.
/// Nome e ingredienti seguono le stesse regole del PUT di una ricetta; in più il peso finale facoltativo.
/// </summary>
public class McpCreateRecipeRequestValidator : IValidator<McpCreateRecipeRequest>
{
    private readonly UpdateRecipeRequestValidator _recipeRules = new();

    public ValidationResult Validate(McpCreateRecipeRequest input)
    {
        var errors = new Dictionary<string, string[]>(
            _recipeRules.Validate(new UpdateRecipeRequest(input.Name, input.Ingredients)).Errors);

        if (input.CookedWeightGrams is { } weight
            && (weight <= 0 || weight > UpdateRecipeRequestValidator.MaxGrams))
        {
            errors["cookedWeightGrams"] = [$"cookedWeightGrams must be greater than 0 and at most {UpdateRecipeRequestValidator.MaxGrams}."];
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
