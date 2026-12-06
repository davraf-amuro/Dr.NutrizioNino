using Dr.NutrizioNino.Api.Models;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida gli argomenti del tool MCP create_recipe, prima di qualsiasi accesso ai dati.</summary>
public class McpCreateRecipeRequestValidator : IValidator<McpCreateRecipeRequest>
{
    public ValidationResult Validate(McpCreateRecipeRequest input)
    {
        var errors = UpdateRecipeRequestValidator.GetErrors(input.Name, input.Ingredients, input.CookedWeightGrams);
        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
