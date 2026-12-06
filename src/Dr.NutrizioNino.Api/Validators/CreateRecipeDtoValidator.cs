using Dr.NutrizioNino.Models.Dto;

namespace Dr.NutrizioNino.Api.Validators;

/// <summary>Valida la forma del POST di una ricetta, prima di qualsiasi accesso ai dati.</summary>
public class CreateRecipeDtoValidator : IValidator<CreateRecipeDto>
{
    /// <summary>Applica le regole comuni a POST, PUT e create_recipe.</summary>
    public ValidationResult Validate(CreateRecipeDto input)
    {
        var errors = UpdateRecipeRequestValidator.GetErrors(input.Name, input.Ingredients, input.CookedWeightGrams);
        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }
}
