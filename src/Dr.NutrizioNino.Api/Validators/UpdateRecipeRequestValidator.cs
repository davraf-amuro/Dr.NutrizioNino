using Dr.NutrizioNino.Api.Models;
using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la forma del PUT di una ricetta, prima di qualsiasi accesso ai dati.</summary>
public class UpdateRecipeRequestValidator : IValidator<UpdateRecipeRequest>
{
    // Limiti: Recipes.Name nvarchar(50); RecipeIngredients.QuantityGrams e Recipes.WeightGrams numeric(6,2).
    public const int MaxNameLength = 50;
    public const int MaxIngredients = 100;
    public const decimal MaxGrams = 9999.99m;

    public ValidationResult Validate(UpdateRecipeRequest input)
    {
        var errors = GetErrors(input.Name, input.Ingredients);
        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    /// <summary>Regole su nome e ingredienti, comuni al PUT e al tool MCP create_recipe.</summary>
    internal static Dictionary<string, string[]> GetErrors(string? rawName, IList<RecipeIngredientDto>? rawIngredients)
    {
        var errors = new Dictionary<string, string[]>();

        var name = rawName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors["name"] = ["name is required."];
        }
        else if (name.Length > MaxNameLength)
        {
            errors["name"] = [$"name must be at most {MaxNameLength} characters."];
        }

        var ingredients = rawIngredients ?? [];
        if (ingredients.Count == 0)
        {
            errors["ingredients"] = ["at least one ingredient is required."];
        }
        else if (ingredients.Count > MaxIngredients)
        {
            errors["ingredients"] = [$"at most {MaxIngredients} ingredients are allowed."];
        }
        else if (ingredients.Any(i => i is null || i.FoodId == Guid.Empty))
        {
            errors["ingredients"] = ["every ingredient needs a valid foodId."];
        }
        else if (ingredients.Select(i => i.FoodId).Distinct().Count() != ingredients.Count)
        {
            errors["ingredients"] = ["the same food cannot appear twice."];
        }
        else if (ingredients.Any(i => i.QuantityGrams <= 0 || i.QuantityGrams > MaxGrams))
        {
            errors["ingredients"] = [$"quantityGrams must be greater than 0 and at most {MaxGrams}."];
        }
        else if (ingredients.Sum(i => i.QuantityGrams) > MaxGrams)
        {
            errors["ingredients"] = [$"the total weight must be at most {MaxGrams} g."];
        }

        return errors;
    }
}
